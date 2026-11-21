#!/bin/bash

# ===============================
# Load Docker Images from TAR Files
# Tag and Push to Registry (Linux)
# ===============================
# ./load-images.sh -v v1.0.2 -r 172.16.2.186:5001 --push

# Default values
VERSION="${VERSION:-v1.0.4}"
REGISTRY="${REGISTRY:-172.16.2.186:5001}"
PUSH="${PUSH:-false}"

# Parse command-line arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        -v|--version)
            VERSION="$2"
            shift 2
            ;;
        -r|--registry)
            REGISTRY="$2"
            shift 2
            ;;
        -p|--push)
            PUSH="true"
            shift
            ;;
        *)
            echo "Unknown option: $1"
            exit 1
            ;;
    esac
done

echo "=================================================="
echo "Loading Docker Images from TAR Files"
echo "=================================================="
echo "Version: $VERSION"
echo "Registry: $REGISTRY"
echo "Push to Registry: $PUSH"
echo "=================================================="
echo ""

# Base directory for tar images
BASE_IMAGE_DIR="./images/$VERSION"

# Service mappings by category (mirrors v1.0.0 / v1.0.1 packaged layout)
declare -A BUSINESS_SERVICES=(
    [payment]="cmibills.payment"
    [posauthentication]="cmibills.posauthentication"
    [merchantconfiguration]="cmibills.merchantconfiguration"
    [notification]="cmibills.notification"
    [thememanagement]="cmibills.thememanagement"
)

declare -A CORE_SERVICES=(
    [administrationservice]="cmibills.administrationservice"
    [auditloggingservice]="cmibills.auditloggingservice"
    [filemanagementservice]="cmibills.filemanagementservice"
    [gdprservice]="cmibills.gdprservice"
    [identityservice]="cmibills.identityservice"
    [languageservice]="cmibills.languageservice"
    [saasservice]="cmibills.saasservice"
)

declare -A FRONT_SERVICES=(
    [webgateway]="cmibills.webgateway"
    [authserver]="cmibills.authserver"
)

# Function to load and push an image
load_and_push_image() {
    local service_name=$1
    local image_name=$2
    local category=$3

    local tar_file="${BASE_IMAGE_DIR}/${category}/cmibills_${service_name}_${VERSION}.tar"
    local full_image_name="${REGISTRY}/${image_name}:${VERSION}"

    if [ ! -f "$tar_file" ]; then
        echo "[ERROR] TAR file not found: $tar_file"
        return 1
    fi

    echo "[LOAD] Loading image from: $tar_file"
    docker load -i "$tar_file"

    if [ $? -ne 0 ]; then
        echo "[ERROR] Failed to load image from $tar_file"
        return 1
    fi

    echo "[TAG] Tagging image: $image_name:$VERSION -> $full_image_name"
    docker tag "${image_name}:${VERSION}" "$full_image_name"

    if [ $? -ne 0 ]; then
        echo "[ERROR] Failed to tag image"
        return 1
    fi

    if [ "$PUSH" = "true" ]; then
        echo "[PUSH] Pushing image to registry: $full_image_name"
        docker push "$full_image_name"

        if [ $? -ne 0 ]; then
            echo "[ERROR] Failed to push image"
            return 1
        fi
    fi

    echo "[SUCCESS] Image loaded successfully: $full_image_name"
    echo ""
}

# Load business services
echo "=================================================="
echo "Loading BUSINESS Services..."
echo "=================================================="
for service_name in "${!BUSINESS_SERVICES[@]}"; do
    image_name="${BUSINESS_SERVICES[$service_name]}"
    load_and_push_image "$service_name" "$image_name" "business"
done

# Load core services
echo "=================================================="
echo "Loading CORE Services..."
echo "=================================================="
for service_name in "${!CORE_SERVICES[@]}"; do
    image_name="${CORE_SERVICES[$service_name]}"
    load_and_push_image "$service_name" "$image_name" "core"
done

# Load front services
echo "=================================================="
echo "Loading FRONT Services..."
echo "=================================================="
for service_name in "${!FRONT_SERVICES[@]}"; do
    image_name="${FRONT_SERVICES[$service_name]}"
    load_and_push_image "$service_name" "$image_name" "front"
done

echo "=================================================="
echo "All images loaded successfully!"
echo "=================================================="
