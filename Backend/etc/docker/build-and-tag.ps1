<#
.SYNOPSIS
  Git-derived, per-service build + tag for CMIBills microservices.

.DESCRIPTION
  Solves "which -b image has which code". For each service it:
    1. Computes the build number from GIT   ->  -bN = commits touching services/<svc>/ since the release base tag.
    2. Builds the image stamped with the exact commit SHA + version (OCI labels + /app/build-info.json).
    3. Pushes it, creates an annotated git tag <svc>/<version>-bN -> the commit, and appends to build-manifest.json.

  Every produced image is then fully traceable:
    docker inspect <img> --format '{{json .Config.Labels}}'      # revision + version
    docker exec <container> cat /app/build-info.json             # service/version/commit/built
    git show <svc>/v1.0.5-bN                                     # the exact source

.PARAMETER Version   Release version, e.g. v1.0.5. Default: current branch name if release/*.
.PARAMETER BaseTag   The previous release tag the -bN counts from. Default: v1.0.4.
.PARAMETER Services  Which services to build. Default: the three that carry the multimerchant delta.
.PARAMETER Push      Actually push image + git tag (otherwise dry-run: compute + build only).
.EXAMPLE
  ./build-and-tag.ps1 -Version v1.0.5 -BaseTag v1.0.4 -Push
#>
[CmdletBinding()]
param(
  [string]$Version,
  [string]$BaseTag = "v1.0.4",
  [string[]]$Services = @("posauthentication","merchantconfiguration","payment"),
  [string]$Registry = "192.168.88.132:5001",
  [string]$DockerContext = "cmibills-tcp",
  [switch]$Push
)
$ErrorActionPreference = "Stop"
$repo = (git rev-parse --show-toplevel).Trim()
if (-not $Version) {
  $branch = (git rev-parse --abbrev-ref HEAD).Trim()
  if ($branch -match '^release/(v[\d.]+)$') { $Version = $Matches[1] } else { throw "Pass -Version (branch '$branch' is not release/vX)." }
}
$sha  = (git rev-parse --short HEAD).Trim()
$full = (git rev-parse HEAD).Trim()
$built = (Get-Date).ToString("s")
$manifestPath = Join-Path $repo "deploy/build-manifest.json"
# -AsHashtable matters: ConvertFrom-Json returns a PSCustomObject, which is NOT an IDictionary,
# so the guard below used to fire on EVERY run and silently throw the loaded ledger away - taking
# the provenance header and every service not in THIS run with it. Load it as a hashtable so the
# file is genuinely read-modify-written.
$manifest = if (Test-Path $manifestPath) { Get-Content $manifestPath -Raw | ConvertFrom-Json -AsHashtable } else { @{} }
if ($manifest -isnot [System.Collections.IDictionary]) { $manifest = @{} }
if (-not $manifest.ContainsKey("services") -or $manifest["services"] -isnot [System.Collections.IDictionary]) { $manifest["services"] = @{} }

# service key -> (project dir, image name)
$map = @{
  posauthentication     = @{ dir="services/posauthentication/CMIBills.POSAuthentication"; img="cmibills.posauthentication" }
  merchantconfiguration = @{ dir="services/merchantconfiguration/CMIBills.MerchantConfiguration"; img="cmibills.merchantconfiguration" }
  payment               = @{ dir="services/payment/CMIBills.Payment"; img="cmibills.payment" }
  notification          = @{ dir="services/notification/CMIBills.Notification"; img="cmibills.notification" }
  identity              = @{ dir="services/identity/CMIBills.IdentityService"; img="cmibills.identityservice" }
  reconciliation        = @{ dir="services/reconciliation/CMIBills.Reconciliation"; img="cmibills.reconciliation" }
  authserver            = @{ dir="apps/auth-server/CMIBills.AuthServer"; img="cmibills.authserver" }
  thememanagement       = @{ dir="services/theme-management/CMIBills.ThemeManagement"; img="cmibills.thememanagement" }
  filemanagement        = @{ dir="services/file-management/CMIBills.FileManagementService"; img="cmibills.filemanagement" }
  webgateway            = @{ dir="gateways/web/CMIBills.WebGateway"; img="cmibills.webgateway" }
}

$results = @()
foreach ($svc in $Services) {
  if (-not $map.ContainsKey($svc)) { Write-Warning "unknown service '$svc' — skipping"; continue }
  $dir = $map[$svc].dir; $img = $map[$svc].img
  # 1) git-derived build number: commits touching this service since the base tag
  $n = (git rev-list --count "$BaseTag..HEAD" -- "$dir/").Trim()
  $ver = "$Version-b$n"
  $tag = "$Registry/$img`:$ver"
  $lastSvcSha = (git log -1 --format="%h" "$BaseTag..HEAD" -- "$dir/").Trim()
  Write-Host "== $svc -> $ver  (svc last touched: $lastSvcSha, HEAD $sha)" -ForegroundColor Cyan

  # 2) publish + build stamped image (Dockerfile reads GIT_SHA / BUILD_VERSION build-args)
  $csproj = Join-Path $repo "$dir/$(Split-Path $dir -Leaf).csproj"
  dotnet publish $csproj -c Release -o "$repo/$dir/bin/Release/net9.0/publish" | Out-Null
  docker --context $DockerContext build `
     --build-arg GIT_SHA=$full --build-arg BUILD_VERSION=$ver --build-arg SERVICE=$svc `
     -t $tag -t "$Registry/$img`:latest" "$repo/$dir"

  if ($Push) {
    # 3) push image + annotated git tag + manifest entry
    docker --context $DockerContext push $tag
    docker --context $DockerContext push "$Registry/$img`:latest"
    git tag -a "$svc/$ver" $full -m "$img $ver ($sha)" 2>$null
    $digest = (docker --context $DockerContext inspect $tag --format '{{index .RepoDigests 0}}' 2>$null)
    # into services{}, where the ledger keeps them - NOT at the root, which left two conflicting
    # answers to "which build is current" in one file.
    $manifest["services"][$svc] = [ordered]@{ version=$ver; commit=$sha; buildNumber=[int]$n; digest="$digest"; built=$built }
  }
  $results += [pscustomobject]@{ Service=$svc; Version=$ver; Commit=$sha }
}

if ($Push) {
  New-Item -ItemType Directory -Force (Split-Path $manifestPath) | Out-Null
  ($manifest | ConvertTo-Json -Depth 6) | Set-Content $manifestPath
  git tag -a "$Version" $full -m "$Version release" 2>$null
  Write-Host "manifest updated + git tags created. Push tags with: git push origin --tags" -ForegroundColor Green
}
$results | Format-Table -AutoSize
