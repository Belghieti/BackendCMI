# Install the repo's git hooks into .git/hooks (PowerShell variant of install.sh).
# Git for Windows executes hooks with its bundled bash, so the bash pre-commit works unchanged.
$repo = (git rev-parse --show-toplevel).Trim()
$src  = Join-Path $repo "etc/git-hooks/pre-commit"
$dst  = Join-Path $repo ".git/hooks/pre-commit"
if ((Test-Path $dst) -and ((Get-FileHash $src).Hash -ne (Get-FileHash $dst).Hash)) {
    Copy-Item $dst "$dst.bak.$(Get-Date -Format yyyyMMddHHmmss)"
    Write-Host ">> existing pre-commit backed up"
}
Copy-Item $src $dst -Force
Write-Host ">> installed: $dst"
Write-Host ">> gate list: $(Join-Path $repo 'etc/git-hooks/test-gate.projects')"
