param (
    [Parameter(Mandatory = $false)]
    [string]$Version = "v1.0.0",
    [Parameter(Mandatory = $false)]
    [string]$Registry = "172.16.2.186:5001",
    [Parameter(Mandatory = $false)]
    [switch]$LoadImages = $false,
    [Parameter(Mandatory = $false)]
    [switch]$PushImages = $false
)

Write-Host "Starting CMIBills Infrastructure..." -ForegroundColor Green

# Load images if requested
if ($LoadImages) {
    Write-Host "Loading images for version: $Version" -ForegroundColor Yellow
    & (Join-Path $PSScriptRoot "load-images.ps1") -Version $Version -Registry $Registry -Push:$PushImages
    
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Failed to load images"
        exit $LASTEXITCODE
    }
}

# docker network create cmibills --label=cmibills
Write-Host "Starting infrastructure services..." -ForegroundColor Green
docker-compose -f docker-compose.infrastructure.yml up -d
Write-Host "Starting business services..." -ForegroundColor Green
docker-compose -f docker-compose.business.yml up -d
Write-Host "Starting core services..." -ForegroundColor Green
docker-compose -f docker-compose.core.yml up -d
Write-Host "Starting front services..." -ForegroundColor Green
docker-compose -f docker-compose.front.yml up -d

Write-Host "`nAll services started successfully!" -ForegroundColor Green
Write-Host "Usage: .\up.ps1 [-Version v1.0.0] [-Registry 172.16.2.186:5001] [-LoadImages] [-PushImages]" -ForegroundColor Cyan

exit $LASTEXITCODE