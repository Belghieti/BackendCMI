# API Documentation - ThemeManagement

## Endpoints disponibles

### Demo
- `GET /api/theme-management/demo/hello` - Test endpoint
- `GET /api/theme-management/demo/hello-authorized` - Test endpoint avec autorisation

### Santé
- `GET /health-status` - Statut de santé du service
- `GET /health-ui` - Interface de monitoring de santé

## Authentification
Ce service utilise JWT Bearer token pour l'authentification.

## Exemples de requêtes
```bash
# Test simple
curl -X GET http://localhost:44339/api/theme-management/demo/hello

# Avec authentification
curl -X GET http://localhost:44339/api/theme-management/demo/hello-authorized \
  -H "Authorization: Bearer ***REMOVED***"
```
