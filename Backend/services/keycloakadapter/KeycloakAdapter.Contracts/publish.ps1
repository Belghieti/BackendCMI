# -----------------------------
# Build, pack, and push NuGet package to Nexus
# -----------------------------

# Clean previous builds
dotnet clean
dotnet restore

# Get version from project file
$version = (Select-Xml -Path ".\KeycloakAdapter.Contracts.csproj" -XPath "//Version").Node.InnerText

# Build project
dotnet build --configuration Release

# Create output directory for packages
$nupkgDir = ".\nupkgs"
if (!(Test-Path $nupkgDir)) { mkdir -Force $nupkgDir }

# Get project name
$projNameNode = Select-Xml -Path ".\KeycloakAdapter.Contracts.csproj" -XPath "//Project/PropertyGroup/PackageId" | Select-Object -First 1
$projName = $projNameNode.Node.InnerText

if (-not $projName) {
    $projName = (Get-Item .\KeycloakAdapter.Contracts.csproj).BaseName
}

# Pack with version - specify the exact project file
dotnet pack ".\KeycloakAdapter.Contracts.csproj" --configuration Release --output $nupkgDir /p:PackageVersion=$version

# Push to Nexus Hosted repository
$package = Get-ChildItem "$nupkgDir\*.nupkg" | Select-Object -Last 1

if ($package) {
    $nexusSource = "NexusHosted"
    $apiKey = "***REMOVED***"  # Use API key from Nexus (not password)
    
    # Push using API key
    dotnet nuget push $package.FullName --source $nexusSource --api-key $apiKey
    
    Write-Host "Package pushed: $projName.$version.nupkg" -ForegroundColor Green
} else {
    Write-Host "No package found to push." -ForegroundColor Red
}