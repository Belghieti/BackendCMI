# Define variables
$solutionPath = "."  # Path of your .NET solution
$serviceName = "cmibills_web"
$serviceImageName = "cmibills.web"
$env = "cmibills/dev"
$privateRegistry = "192.168.88.132:5001"
$imageName = "$privateRegistry/$serviceImageName".ToLower()
$dockerNetwork = "cmibills"  # Docker network
$hostIP  = "host-gateway" # Special DNS name for the host machine in Docker
$hostPortHttp1 = 44324  # HTTP/1 port from app config
$containerPortHttp1 = 44324  # HTTP/1 port inside the container
$hostPortHttp2 = 7020  # HTTP/2 (gRPC) port on the host
$containerPortHttp2 = 7020  # HTTP/2 (gRPC) port inside the container

# Step 1: Rebuild the solution in Release mode
Write-Host "Step 1: Rebuilding the solution in Release mode..."
Set-Location -Path $solutionPath
dotnet publish -c Release -o ./bin/Release/net9.0/publish/

# Step 2: Build Docker image and push to private registry
Write-Host "Step 2: Building Docker image and pushing to private registry..."
docker build -t $imageName -f ./Dockerfile .
docker push $imageName

# Step 3: Check if the image exists locally and compare with the registry
Write-Host "Step 3: Checking for updates in the private registry..."
$localImageId = docker images -q $imageName
$remoteImageId = docker manifest inspect $imageName | Select-String -Pattern "digest" -SimpleMatch

if ($localImageId -eq $remoteImageId) {
    Write-Host "No new version detected. Exiting..."
    exit
}

# Step 4: If a new version is detected, update the local image and restart the container
Write-Host "Step 4: New version detected. Updating local image and restarting container..."

# Pull the latest image from the private registry
docker pull $imageName

# Stop and remove the existing container if it exists
$containerId = docker ps -aq -f "name=$serviceName"
if ($containerId) {
    Write-Host "Stopping and removing existing container..."
    docker stop $containerId
    docker rm -f $containerId
}

# Run the new container
# Run the new container
Write-Host "Starting new container..."
docker run -d `
    --name $serviceName `
    --network $dockerNetwork `
    --add-host "localhost:$hostIP" `
    -p "$hostPortHttp1`:$containerPortHttp1" `
    -p "$hostPortHttp2`:$containerPortHttp2" `
    -e RabbitMQ__Connections__Default__HostName="rabbitmq" `
    -e Kestrel__Endpoints__Http__Url="http://0.0.0.0:$containerPortHttp1" `
    -e Kestrel__Endpoints__gRPC__Url="http://0.0.0.0:$containerPortHttp2" `
    $imageName
    

Write-Host "Deployment completed successfully!" 