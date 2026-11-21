# CMIBills Versioned Deployment Guide

## Overview

This guide explains how to use the versioned image deployment system for CMIBills microservices. The system allows you to work with specific versions (e.g., v1.0.0) of Docker images that are stored as TAR files and can be loaded, tagged, and deployed to your environment.

## Components

### 1. TAR Image Files
- Located in: `etc/docker/images/v1.0.0/{business,core,front}/`
- Naming convention: `cmibills_<service-name>_v1.0.0.tar`
- These are pre-built Docker images packaged as TAR archives

### 2. load-images.ps1 Script
Loads TAR images, tags them for the registry, and optionally pushes them.

**Usage:**
```powershell
# Load images locally for v1.0.0
.\load-images.ps1 -Version v1.0.0

# Load and push to registry
.\load-images.ps1 -Version v1.0.0 -Registry 172.16.2.186:5001 -Push

# Load for a different version
.\load-images.ps1 -Version v1.0.1 -Registry 172.16.2.186:5001
```

**Parameters:**
- `-Version`: Docker image version (default: v1.0.0)
- `-Registry`: Docker registry URL (default: 172.16.2.186:5001)
- `-Push`: Push images to registry after loading (optional)

**What it does:**
1. Loads each TAR file using `docker load`
2. Tags the image for the target registry with version tag
3. Optionally pushes to the registry
4. Provides a summary report

### 3. Updated up.ps1 Script
Enhanced startup script that can automatically load images before starting services.

**Usage:**
```powershell
# Start services with pre-existing images
.\up.ps1

# Load images then start services
.\up.ps1 -LoadImages -Version v1.0.0

# Load, push to registry, and start services
.\up.ps1 -LoadImages -Push -Version v1.0.0

# Use custom registry
.\up.ps1 -LoadImages -Registry 172.16.2.186:5001 -Version v1.0.0
```

**Parameters:**
- `-Version`: Docker image version (default: v1.0.0)
- `-Registry`: Docker registry URL (default: 172.16.2.186:5001)
- `-LoadImages`: Load images from TAR files before starting (optional)
- `-PushImages`: Push images to registry (optional, only with -LoadImages)

**What it does:**
1. Optionally loads and tags images
2. Starts infrastructure services (consul, postgresql, mysql, redis, etc.)
3. Starts business services (payment, notification, etc.)
4. Starts core services (administration, identity, etc.)
5. Starts front services (webgateway, authserver)

## Docker-Compose Files Updated

All docker-compose files now reference versioned images:

- `docker-compose.business.yml` - Business services with `:v1.0.0` tag
- `docker-compose.core.yml` - Core services with `:v1.0.0` tag
- `docker-compose.front.yml` - Front services with `:v1.0.0` tag

**Example:**
```yaml
cmibills_payment:
  image: 172.16.2.186:5001/cmibills.payment:v1.0.0
```

## Deployment Workflows

### Workflow 1: Local Development (No Registry)

```powershell
cd etc/docker

# Load images from TAR files locally
.\load-images.ps1 -Version v1.0.0

# Start all services (will use locally loaded images)
.\up.ps1
```

### Workflow 2: Registry Push and Deployment

```powershell
cd etc/docker

# Load images and push to registry
.\load-images.ps1 -Version v1.0.0 -Registry 172.16.2.186:5001 -Push

# Start services (will pull from registry)
.\up.ps1
```

### Workflow 3: Automated Deployment

```powershell
cd etc/docker

# One-command deployment: Load images and start services
.\up.ps1 -LoadImages -Push -Version v1.0.0 -Registry 172.16.2.186:5001
```

## Services Included

### Business Services (5)
- cmibills.payment
- cmibills.notification
- cmibills.posauthentication
- cmibills.merchantconfiguration
- cmibills.thememanagement

### Core Services (7)
- cmibills.administrationservice
- cmibills.auditloggingservice
- cmibills.filemanagementservice
- cmibills.gdprservice
- cmibills.identityservice
- cmibills.languageservice
- cmibills.saasservice

### Front Services (2)
- cmibills.webgateway
- cmibills.authserver

## Troubleshooting

### Images not loading
```powershell
# Check if TAR files exist
Get-ChildItem .\images\v1.0.0\*\*.tar -Recurse

# Verify Docker daemon is running
docker ps
```

### Images not found in registry
```powershell
# Push images manually
.\load-images.ps1 -Version v1.0.0 -Push
```

### Check loaded images
```powershell
docker images | grep cmibills
```

### View service status
```powershell
docker-compose -f docker-compose.infrastructure.yml ps
docker-compose -f docker-compose.business.yml ps
docker-compose -f docker-compose.core.yml ps
docker-compose -f docker-compose.front.yml ps
```

## Version Management

To use a different version (e.g., v1.0.1):

1. Ensure TAR files exist in `etc/docker/images/v1.0.1/`
2. Update docker-compose files (optional, but recommended):
   ```bash
   # Search for :v1.0.0 and replace with :v1.0.1
   ```
3. Run deployment with new version:
   ```powershell
   .\load-images.ps1 -Version v1.0.1
   .\up.ps1
   ```

## Notes

- TAR files must be in the correct location for the version and category (business/core/front)
- Images are tagged with the version in both local and registry names
- The registry defaults to `172.16.2.186:5001` but can be customized
- All services use environment files from `docker-environnement/` folder
- Services maintain volumes for data persistence
- All services connect to the external `cmibills` network
