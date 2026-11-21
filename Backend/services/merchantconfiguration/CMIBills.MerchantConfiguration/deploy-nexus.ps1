# Script de déploiement simplifié pour TPE Configuration
# Define variables
$solutionPath = "."
$serviceName = "cmibills_merchantconfiguration"
$serviceImageName = "cmibills.merchantconfiguration"
$privateRegistry = "192.168.88.132:5001"
$imageName = "$privateRegistry/$serviceImageName".ToLower()
$dockerNetwork = "cmibills"
$hostPortHttp1 = 44301
$containerPortHttp1 = 44301
$hostPortHttp2 = 7005
$containerPortHttp2 = 7005

# Step 1: Build et publish
Write-Host "Step 1: Building and publishing the solution..."
Set-Location -Path $solutionPath
dotnet publish -c Release -o ./bin/Release/net9.0/publish/

# Step 2: Build Docker image (sans push pour éviter les erreurs de registre)
Write-Host "Step 2: Building Docker image..."
docker build -t $imageName -f ./Dockerfile .

# Step 3: Stop et remove container existant
Write-Host "Step 3: Stopping existing container..."
$containerId = docker ps -aq -f "name=$serviceName"
if ($containerId) {
    Write-Host "Stopping and removing existing container..."
    docker stop $containerId
    docker rm -f $containerId
}

# Step 4: Run nouveau container avec configuration corrigée
Write-Host "Step 4: Starting new container..."
docker run -d `
    --name $serviceName `
    --network $dockerNetwork `
    -p "$hostPortHttp1`:$containerPortHttp1" `
    -p "$hostPortHttp2`:$containerPortHttp2" `
    -e RabbitMQ__Connections__Default__HostName="rabbitmq" `
    -e ASPNETCORE_URLS="http://*:$containerPortHttp1" `
    $imageName

Write-Host "Deployment completed successfully!"
Write-Host "Service available at: http://192.168.88.132:$hostPortHttp1"
