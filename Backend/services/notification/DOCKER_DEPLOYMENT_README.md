# 🚀 Déploiement Docker - CMIBills Notification Service

## Prérequis

### 1. Configuration Docker
```bash
# Créer le contexte Docker pour la machine distante
docker context create cmibills-tcp --docker "host=tcp://192.168.88.132:2375"

# Utiliser le contexte
docker context use cmibills-tcp
```

### 2. Services externes requis
- **PostgreSQL** (port 5432)
- **Redis** (port 6379)
- **RabbitMQ** (port 5672)
- **Ntfy Server** (port 8066)
- **Elasticsearch** (port 9200)
- **Auth Server** (port 44306)

## Déploiement

### Option 1: Script automatique
```bash
# Exécuter le script de déploiement
.\deploy-docker.ps1
```

### Option 2: Commandes manuelles
```bash
# Build de l'image
docker build -t cmibills-notification:latest -f CMIBills.Notification/Dockerfile .

# Déploiement
docker-compose up -d

# Vérifier l'état
docker-compose ps
```

## Configuration

### Variables d'environnement
Le fichier `docker-compose.yml` utilise les variables suivantes :
- `DATABASE_HOST=postgres` (service interne)
- `REDIS_HOST=redis` (service interne)
- `RABBITMQ_HOST=rabbitmq` (service interne)
- `NTFY_BASE_URL=http://ntfy:80` (service interne)
- `AUTH_SERVER_HOST=192.168.88.132` (service externe)

### Ports exposés
- **44336** : Service de notification (ASP.NET Core)
- **5432** : PostgreSQL
- **6379** : Redis
- **5672** : RabbitMQ
- **8066** : Ntfy Server
- **9200** : Elasticsearch

## Monitoring

### Logs
```bash
# Voir tous les logs
docker-compose logs -f

# Logs d'un service spécifique
docker-compose logs -f cmibills-notification
```

### État des services
```bash
docker-compose ps
```

## Arrêt et nettoyage

```bash
# Arrêter tous les services
docker-compose down

# Arrêter et supprimer les volumes
docker-compose down -v

# Supprimer les images
docker-compose down --rmi all
```

## Architecture réseau

```
┌─────────────────┐    ┌──────────────────┐    ┌─────────────────┐
│   Client Apps   │    │  Auth Server     │    │   PostgreSQL    │
│  (Mobile/Web)   │◄──►│  192.168.88.132  │◄──►│  192.168.88.132 │
└─────────────────┘    │      :44306      │    │      :5432      │
                       └──────────────────┘    └─────────────────┘
                              │
                              ▼
┌─────────────────┐    ┌──────────────────┐
│   Notification  │    │      Redis       │
│   Service       │◄──►│   192.168.88.132 │
│ 192.168.88.132  │    │       :6379      │
│     :44336      │    └──────────────────┘
└─────────────────┘
         │
         ▼
┌─────────────────┐    ┌──────────────────┐
│   RabbitMQ      │    │   Ntfy Server    │
│ 192.168.88.132  │    │  192.168.88.132  │
│     :5672       │    │      :8066       │
└─────────────────┘    └──────────────────┘
```

## Troubleshooting

### Erreur de connexion
- Vérifier que le contexte Docker pointe vers la bonne machine
- S'assurer que Docker est accessible sur le port 2375

### Services ne démarrent pas
- Vérifier les logs : `docker-compose logs [service-name]`
- Vérifier la connectivité réseau entre les services

### Base de données
- Vérifier les migrations : `docker-compose exec cmibills-notification dotnet ef database update`

## Sécurité

⚠️ **Important** :
- Le déploiement actuel est configuré pour le développement
- En production, ajouter SSL/TLS
- Configurer les mots de passe sécurisés
- Restreindre l'accès réseau
- Activer les secrets Docker

## Support

Pour plus d'informations :
- Consulter le README principal
- Vérifier les logs des services
- Tester la connectivité réseau
