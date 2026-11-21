# ===============================
# Build and Export Docker Image to .tar
# ===============================

param(
    [Parameter(Mandatory = $false)]
    [string]$Version = "v1.0.4"
)

# --- Variables ---
$serviceName = "cmibills_payment"
$serviceImageName = "cmibills.payment"
$imageTag = $Version
$imageName = "$serviceImageName`:$imageTag".ToLower()

# Output configuration
$outputDir = "./docker-images"
$tarFileName = "${serviceName}_${imageTag}.tar"
$tarFilePath = Join-Path $outputDir $tarFileName

# Docker build configuration
$solutionPath = "."

# --- Step 1: Build .NET Project ---
Write-Host "[TOOL] Step 1: Publishing .NET project in Release mode..."
Set-Location -Path $solutionPath
dotnet publish -c Release -o ./bin/Release/net9.0/publish/

if ($LASTEXITCODE -ne 0) {
    Write-Error "[ERROR] .NET publish failed!"
    exit 1
}

# --- Step 2: Build Docker Image ---
Write-Host "[DOCKER] Step 2: Building Docker image..."
docker build -t $imageName -f ./Dockerfile .

if ($LASTEXITCODE -ne 0) {
    Write-Error "[ERROR] Docker build failed!"
    exit 1
}

# --- Step 3: Create output directory ---
Write-Host "[FOLDER] Step 3: Creating output directory..."
if (-not (Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir | Out-Null
}

# --- Step 4: Save Docker image to .tar file ---
Write-Host "[SAVE] Step 4: Saving Docker image to .tar file..."
docker save -o $tarFilePath $imageName

if ($LASTEXITCODE -ne 0) {
    Write-Error "[ERROR] Docker save failed!"
    exit 1
}

# Get file size
$fileSize = (Get-Item $tarFilePath).Length / 1MB
Write-Host "[SUCCESS] Image saved successfully!"
Write-Host "[PACKAGE] File: $tarFilePath"
Write-Host "[INFO] Size: $([math]::Round($fileSize, 2)) MB"