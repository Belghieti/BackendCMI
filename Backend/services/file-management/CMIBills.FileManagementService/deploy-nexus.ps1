# ===============================
# Deploy cmibills_filemanagementservice to Nexus Docker Registry
# ===============================

# --- Load .env file ---
$envFilePath = ".\.env"
if (Test-Path $envFilePath) {
    Get-Content $envFilePath | ForEach-Object {
        if ($_ -match "^\s*([^#][^=]+)=(.+)$") {
            $name = $matches[1].Trim()
            $value = $matches[2].Trim()
            [System.Environment]::SetEnvironmentVariable($name, $value)
        }
    }
} else {
    Write-Error "⚠️ .env file not found at $envFilePath"
    exit 1
}

# --- Variables from .env ---
$registryHost = $env:NEXUS_HOST
$dockerUser = $env:NEXUS_USER
$dockerPass = $env:NEXUS_PASSWORD

# Service-specific variables
$serviceName = "cmibills_filemanagementservice"
$serviceImageName = "cmibills.filemanagementservice"
$imageName = "$registryHost/$serviceImageName".ToLower()

# Docker runtime configuration
$solutionPath = "."  # Path to .NET solution
$dockerNetwork = "cmibills"
$hostIP  = "host-gateway"
$hostPortHttp1 = 44381
$containerPortHttp1 = 44381
$hostPortHttp2 = 7013
$containerPortHttp2 = 7013

# --- Step 1: Build .NET Project ---
Write-Host "🛠 Step 1: Publishing .NET project in Release mode..."
Set-Location -Path $solutionPath
dotnet publish -c Release -o ./bin/Release/net9.0/publish/

# --- Step 2: Build Docker Image ---
Write-Host "🐳 Step 2: Building Docker image..."
docker build -t $imageName -f ./Dockerfile .

# --- Step 3: Login to Nexus Registry ---
Write-Host "🔐 Step 3: Logging into Nexus Docker registry..."
$dockerPass | docker login $registryHost -u $dockerUser --password-stdin

# --- Step 4: Push Image to Nexus ---
Write-Host "📦 Step 4: Pushing image to Nexus registry..."
docker push $imageName

# --- Step 5: Deploy container locally ---
Write-Host "🚀 Step 5: Deploying container locally..."

# Stop old container if exists
$containerId = docker ps -aq -f "name=$serviceName"
if ($containerId) {
    Write-Host "🧹 Stopping and removing existing container..."
    docker stop $containerId
    docker rm -f $containerId
}

# Pull latest image
docker pull $imageName

# Run new container
Write-Host "▶️ Starting new container..."
docker run -d `
    --name $serviceName `
    --network $dockerNetwork `
    --add-host "localhost:$hostIP" `
    -p "$hostPortHttp1`:$containerPortHttp1" `
    -p "$hostPortHttp2`:$containerPortHttp2" `
    -e RabbitMQ__Connections__Default__HostName="rabbitmq" `
    -e Kestrel__Endpoints__Http__Url="http://$hostIP`:$hostPortHttp1" `
    -e Kestrel__Endpoints__gRPC__Url="http://$hostIP`:$hostPortHttp2" `
    $imageName

Write-Host "✅ Deployment completed successfully!"
Write-Host "Service available at: http://$hostIP:$hostPortHttp1"