#!/bin/bash

# Script de déploiement Docker pour CMIBills Notification Service
echo "🚀 Déploiement du service de notification CMIBills en cours..."

# Variables de configuration
DOCKER_CONTEXT="cmibills-tcp"
NETWORK_NAME="cmibills-network"
SERVICE_NAME="cmibills-notification"

# Vérifier le contexte Docker
echo "🔍 Vérification du contexte Docker..."
docker context use $DOCKER_CONTEXT

# Créer le réseau Docker si nécessaire
echo "🌐 Création du réseau Docker..."
docker network create $NETWORK_NAME 2>/dev/null || echo "Réseau déjà existant"

# Build de l'image
echo "🔨 Build de l'image Docker..."
docker build -t $SERVICE_NAME:latest -f CMIBills.Notification/Dockerfile .

# Déploiement avec docker-compose
echo "🐳 Déploiement avec Docker Compose..."
docker-compose up -d

# Attendre que les services démarrent
echo "⏳ Attente du démarrage des services..."
sleep 30

# Vérifier l'état des services
echo "🔍 Vérification de l'état des services..."
docker-compose ps

echo "✅ Déploiement terminé!"
echo "📱 Service de notification accessible sur http://192.168.88.132:44336"
echo "🔧 Pour voir les logs: docker-compose logs -f"
echo "🛑 Pour arrêter: docker-compose down"
