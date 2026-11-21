param (
    [Parameter(Mandatory = $false)]
    [string]$Version = "v1.0.0",
    [Parameter(Mandatory = $false)]
    [string]$Registry = "172.16.2.186:5001",
    [Parameter(Mandatory = $false)]
    [switch]$Push = $false
)

$currentFolder = Split-Path -Parent $MyInvocation.MyCommand.Path
$imagesFolder = Join-Path $currentFolder "images" $Version

Write-Host "Loading Docker images from version: $Version" -ForegroundColor Green -BackgroundColor Black
Write-Host "Images folder: $imagesFolder" -ForegroundColor Cyan
Write-Host "Target Registry: $Registry" -ForegroundColor Cyan

if (!(Test-Path $imagesFolder)) {
    Write-Error "Images folder not found: $imagesFolder"
    exit 1
}

# Define the mapping of tar files to image names
$imageMapping = @(
    @{
        TarFile   = "cmibills_payment_${Version}.tar"
        ImageName = "cmibills/payment"
        Category  = "business"
    },
    @{
        TarFile   = "cmibills_notification_${Version}.tar"
        ImageName = "cmibills/notification"
        Category  = "business"
    },
    @{
        TarFile   = "cmibills_posauthentication_${Version}.tar"
        ImageName = "cmibills/posauthentication"
        Category  = "business"
    },
    @{
        TarFile   = "cmibills_merchantconfiguration_${Version}.tar"
        ImageName = "cmibills/merchantconfiguration"
        Category  = "business"
    },
    @{
        TarFile   = "cmibills_thememanagement_${Version}.tar"
        ImageName = "cmibills/thememanagement"
        Category  = "business"
    },
    @{
        TarFile   = "cmibills_administrationservice_${Version}.tar"
        ImageName = "cmibills/administrationservice"
        Category  = "core"
    },
    @{
        TarFile   = "cmibills_auditloggingservice_${Version}.tar"
        ImageName = "cmibills/auditloggingservice"
        Category  = "core"
    },
    @{
        TarFile   = "cmibills_filemanagementservice_${Version}.tar"
        ImageName = "cmibills/filemanagementservice"
        Category  = "core"
    },
    @{
        TarFile   = "cmibills_gdprservice_${Version}.tar"
        ImageName = "cmibills/gdprservice"
        Category  = "core"
    },
    @{
        TarFile   = "cmibills_identityservice_${Version}.tar"
        ImageName = "cmibills/identityservice"
        Category  = "core"
    },
    @{
        TarFile   = "cmibills_languageservice_${Version}.tar"
        ImageName = "cmibills/languageservice"
        Category  = "core"
    },
    @{
        TarFile   = "cmibills_saasservice_${Version}.tar"
        ImageName = "cmibills/saasservice"
        Category  = "core"
    },
    @{
        TarFile   = "cmibills_authserver_${Version}.tar"
        ImageName = "cmibills/authserver"
        Category  = "front"
    },
    @{
        TarFile   = "cmibills_webgateway_${Version}.tar"
        ImageName = "cmibills/webgateway"
        Category  = "front"
    }
)

$successCount = 0
$errorCount = 0

foreach ($mapping in $imageMapping) {
    $tarPath = Join-Path $imagesFolder $mapping.Category $mapping.TarFile
    
    if (!(Test-Path $tarPath)) {
        Write-Warning "TAR file not found: $tarPath"
        $errorCount++
        continue
    }
    
    Write-Host "`nLoading: $($mapping.ImageName)" -ForegroundColor Yellow
    
    # Load the tar file
    docker load -i $tarPath
    
    if (-Not $?) {
        Write-Error "Failed to load: $tarPath"
        $errorCount++
        continue
    }
    
    # Tag the image for the registry
    $registryImage = "${Registry}/$($mapping.ImageName):${Version}"
    Write-Host "Tagging as: $registryImage" -ForegroundColor Cyan
    
    docker tag "$($mapping.ImageName):${Version}" $registryImage
    
    if (-Not $?) {
        Write-Error "Failed to tag: $($mapping.ImageName)"
        $errorCount++
        continue
    }
    
    # Push to registry if requested
    if ($Push) {
        Write-Host "Pushing to registry: $registryImage" -ForegroundColor Cyan
        docker push $registryImage
        
        if (-Not $?) {
            Write-Error "Failed to push: $registryImage"
            $errorCount++
            continue
        }
    }
    
    $successCount++
}

Write-Host "`n========================================" -ForegroundColor Green
Write-Host "Summary:" -ForegroundColor Green
Write-Host "  Loaded: $successCount" -ForegroundColor Green
Write-Host "  Errors: $errorCount" -ForegroundColor $(if ($errorCount -gt 0) { "Red" } else { "Green" })
Write-Host "========================================`n" -ForegroundColor Green

if ($Push) {
    Write-Host "All images have been loaded, tagged, and pushed to: $Registry" -ForegroundColor Green
}
else {
    Write-Host "All images have been loaded and tagged locally." -ForegroundColor Green
    Write-Host "To push them to the registry, run: .\load-images.ps1 -Version $Version -Registry $Registry -Push" -ForegroundColor Cyan
}

exit $errorCount
