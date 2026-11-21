# Runbook - Payment Service

**Service:** Payment Service  
**Responsable:** Badre Zouiri  
**Oncall:** DevOps Team CMI Bills

## Service Overview

| Attribut | Valeur |
|----------|--------|
| **Service Name** | Payment Service |
| **Port** | 44369 |
| **Repository** | services/payment/ |
| **Docker Image** | cmibills/payment:latest |
| **Dependencies** | PostgreSQL, Redis, CMI Gateway, RabbitMQ |
| **SLA** | 99.9% uptime, <3s response time |
| **Criticality** | CRITICAL - Service cœur métier |

## Architecture

### Dependencies
```
Payment Service (44369)
├── PostgreSQL (5432) - Données transactions
├── Redis (6379) - Cache sessions et config
├── CMI Gateway (https://gateway.cmi.ma) - Traitement bancaire
├── RabbitMQ (5672) - Événements asynchrones
├── POS Auth Service (44347) - Validation terminaux
└── Merchant Config (44301) - Configuration PDV
```

### Health Checks
- **Application:** https://localhost:44369/health
- **Database:** Connection pool status dans logs
- **External:** CMI Gateway ping
- **Cache:** Redis connectivity check

## Monitoring

### Métriques Clés (Prometheus)
```promql
# Response time 95th percentile
histogram_quantile(0.95, payment_request_duration_seconds_bucket)

# Error rate
rate(payment_requests_total{status=~"5.."}[5m]) * 100

# Throughput
rate(payment_requests_total[1m])

# Database connections  
payment_db_connections_active / payment_db_connections_max * 100
```

### Alertes Configurées
- **High Error Rate:** >5% erreurs sur 5min → PagerDuty
- **High Latency:** >3s response time 95th percentile → Slack  
- **Database Issues:** Connection pool >90% → PagerDuty
- **External API Failure:** CMI Gateway down → PagerDuty

### Dashboards
- **Grafana:** https://monitoring.cmibills.ma/payment-service
- **Application Insights:** Service map et dependencies
- **Elasticsearch:** https://logs.cmibills.ma (index: payment-*)

## Common Issues

### Issue #1: Payment Timeout Errors

**Symptoms:**
- HTTP 504 Gateway Timeout responses
- Increased response times in metrics  
- Customer complaints about payment failures

**Investigation Steps:**
```bash
# 1. Check service health
kubectl get pods -l app=payment-service -n cmibills
kubectl logs -l app=payment-service --tail=100 -n cmibills

# 2. Check database performance
kubectl exec payment-service-xxx -n cmibills -- \
  psql -h postgres -c "SELECT pid, state, query_start, query FROM pg_stat_activity WHERE state = 'active';"

# 3. Check external dependencies
kubectl exec payment-service-xxx -n cmibills -- \
  curl -v --connect-timeout 5 https://gateway.cmi.ma/health

# 4. Check resource usage
kubectl top pods -l app=payment-service -n cmibills
```

**Resolution:**
1. **Scale service** si CPU/Memory élevé : `kubectl scale deployment payment-service --replicas=5 -n cmibills`
2. **Database issues** → Escalate to DBA team
3. **CMI Gateway issues** → Contact CMI Network Operations  
4. **Code issues** → Check recent deployments, potential rollback

**Prevention:**
- Monitor database connection pool usage
- Set up proactive scaling based on transaction volume
- Implement circuit breaker for external calls

### Issue #2: Database Connection Pool Exhaustion

**Symptoms:**
- "Connection pool exhausted" errors in logs
- New payment requests failing
- Existing payments completing normally

**Investigation:**
```bash
# Check connection pool status
kubectl logs payment-service-xxx -n cmibills | grep "connection pool"

# Database active connections
kubectl exec postgres-0 -n infrastructure -- \
  psql -c "SELECT count(*) as active_connections FROM pg_stat_activity WHERE state = 'active';"
```

**Resolution:**
```bash
# 1. Immediate - Restart service to reset pool
kubectl rollout restart deployment/payment-service -n cmibills

# 2. Configuration fix - Increase pool size
kubectl edit configmap payment-service-config -n cmibills
# Edit: MaxPoolSize from 20 to 50

# 3. Apply changes
kubectl rollout restart deployment/payment-service -n cmibills
```

**Prevention:**
- Monitor connection pool metrics
- Implement connection pool warming
- Review and optimize database queries

### Issue #3: CMI Gateway Integration Failure  

**Symptoms:**
- Payments stuck in "processing" status
- Gateway API calls returning HTTP 5xx
- Transaction authorization failures

**Investigation:**
```bash
# Check gateway connectivity
kubectl exec payment-service-xxx -n cmibills -- \
  curl -v https://gateway.cmi.ma/health

# Check certificate expiration
kubectl exec payment-service-xxx -n cmibills -- \
  openssl s_client -connect gateway.cmi.ma:443 -servername gateway.cmi.ma 2>/dev/null | \
  openssl x509 -noout -dates

# Check API key validity
kubectl get secret gateway-api-key -n cmibills -o yaml
```

**Resolution:**
1. **Certificate issues:** Renew certificates avec équipe CMI
2. **API key expired:** Request new API key from CMI
3. **Gateway maintenance:** Check with CMI NOC for maintenance windows
4. **Network issues:** Verify connectivity from cluster to CMI network

**Escalation:**
- CMI NOC: +212-522-xxx-xxx
- CMI Gateway Team: gateway-support@cmi.ma

## Scaling

### Horizontal Scaling
```bash
# Manuel scaling
kubectl scale deployment payment-service --replicas=10 -n cmibills

# Auto-scaling (HPA configuré)
kubectl get hpa payment-service -n cmibills

# Metrics pour scaling decisions
kubectl top pods -l app=payment-service -n cmibills
```

### Vertical Scaling
```yaml
# Augmenter resources si nécessaire
resources:
  requests:
    memory: "1Gi"
    cpu: "500m"
  limits:
    memory: "2Gi"
    cpu: "1000m"
```

## Disaster Recovery

### Backup
- **Database:** Backup automatique PostgreSQL daily à 2h00 GMT
- **Configuration:** Stored in Git + Helm values
- **Certificates:** Backup sécurisé dans Azure Key Vault

### Recovery Procedures
```bash
# 1. Service unavailable - Redeploy from last known good
kubectl rollout undo deployment/payment-service -n cmibills

# 2. Database corruption - Restore from backup
./scripts/restore-payment-db.ps1 --backup-date=2025-09-03

# 3. Complete disaster - Deploy to secondary cluster
./scripts/disaster-recovery.ps1 --target-cluster=secondary
```

### RTO/RPO Targets
- **RTO (Recovery Time Objective):** 30 minutes
- **RPO (Recovery Point Objective):** 5 minutes
- **Communication:** Status page updated within 5 minutes

## Security Procedures

### Security Incident Response
```bash
# 1. Immediate containment
kubectl apply -f security/isolation-networkpolicy.yaml
kubectl scale deployment payment-service --replicas=0 -n cmibills

# 2. Forensic preservation
kubectl logs payment-service-xxx -n cmibills > incident-logs-$(date).txt
./scripts/forensic-dump.ps1 --service=payment

# 3. Investigation
# Contact security team: security@cmibills.ma
```

### Certificate Rotation
```bash
# Rotate TLS certificates (monthly)
./scripts/rotate-tls-certs.ps1 --service=payment

# Rotate API keys (quarterly)  
./scripts/rotate-api-keys.ps1 --service=payment
```

## Performance Tuning

### Database Optimization
```sql
-- Index optimization queries
SELECT schemaname, tablename, indexname, idx_scan, idx_tup_read 
FROM pg_stat_user_indexes 
WHERE schemaname = 'cmibills_payment'
ORDER BY idx_scan ASC;

-- Query performance analysis
SELECT query, total_time, mean_time, calls
FROM pg_stat_statements
WHERE query LIKE '%Payment%'
ORDER BY total_time DESC;
```

### Cache Optimization
```bash
# Redis performance check
kubectl exec redis-0 -n infrastructure -- redis-cli INFO stats
kubectl exec redis-0 -n infrastructure -- redis-cli SLOWLOG GET 10
```

## Contacts

### Escalation Matrix
| Issue Type | Contact | Response SLA |
|------------|---------|--------------|
| **Service Down** | Badre Zouiri + DevOps oncall | 15 minutes |
| **Performance** | Development Team | 1 hour |
| **Security** | Security Team | 30 minutes |
| **Database** | DBA Team | 1 hour |
| **External API** | CMI NOC | 30 minutes |

### Key Personnel
- **Service Owner:** Badre Zouiri (badre.zouiri@cmi.ma)
- **Lead Developer:** [Dev Lead] ([email])
- **DevOps Lead:** [DevOps Lead] ([email])
- **DBA:** [DBA] ([email])

---

**Last Updated:** 04/09/2025 by Badre Zouiri  
**Next Review:** 04/10/2025  
**Version:** 1.0




