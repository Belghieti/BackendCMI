# État de remédiation — Email (prêt à envoyer)

**À :** Équipe Sécurité / Infrastructure CMI
**Cc :** Direction de projet CMIBills
**De :** Équipe Plateforme B3G
**Objet :** CMIBills — Remédiation du scan PCI : état d'avancement et répartition des actions (Applicatif vs Hôte)

---

Bonjour,

Suite au scan PCI (Qualys) de la plateforme CMIBills, B3G a réalisé un tri complet des constats et a déjà corrigé les éléments critiques relevant de l'applicatif. Vous trouverez ci-dessous une synthèse — les identifiants Qualys (**QID**) sont indiqués pour permettre le suivi de chaque point dans le rapport.

## Synthèse
- **110 constats uniques** analysés et triés ; un responsable attribué à chacun (applicatif vs hôte).
- L'élément applicatif **de plus haute sévérité** (Redis non authentifié et obsolète) a été **corrigé**.
- Les éléments applicatifs **restants sont de sévérité faible/mineure** (durcissement), en cours et planifiés pour la prochaine livraison.
- Les éléments **de sévérité plus élevée encore ouverts sont au niveau hôte/système** (SSH, reverse proxy, pare-feu) et nécessitent une action **CMI**.

## ✅ Réalisé par B3G
- **Analyse et tri complets** des 110 constats, dont l'identification des faux positifs à contester auprès de l'ASV.
- **Redis (Critique) :** mise à niveau vers une version corrigée, **authentification activée**, **exposition réseau supprimée**. Validé de bout en bout.
  → **QID 19994, 733259** (CVE-2025-49844), **732736, 732158, 732735, 731821, 731824, 732157, 732457, 45310, 45312**.
- **Durcissement de la passerelle Web — développé et validé** (déploiement contrôlé, prêt pour la livraison) :
  - En-têtes de sécurité HTTP (CSP report-only, X-Frame-Options, X-Content-Type-Options, Referrer-Policy) → **QID 48001, 48131**.
  - Désactivation de Swagger en production → **QID 150004**.
  - Gestion des erreurs en production (aucune fuite de trace) → **QID 150042**.
  - Suppression de la bannière serveur → **QID 45266**.
- **Durcissement transport/cookies de l'Auth Server — préparé et validé par diagnostic** (terminaison TLS à certificat d'autorité reconnue confirmée).
  → **QID 13162, 150319, 150053, 86728, 150226**.

## 🔄 Reste à faire côté B3G — sévérité faible / mineure, en cours
- Déploiement en livraison du durcissement passerelle & auth-server sur l'environnement cible.
- Passage de la CSP de **report-only → appliquée** après une courte période d'observation → **QID 48001**.
- **Attribut `Secure` des cookies en HTTPS** — défense en profondeur (transport déjà protégé par la terminaison TLS) → **QID 13162, 150319**.
- Hygiène des ports de services internes — défense en profondeur → **QID 152736, 82023, 45329, 48080**.
- Durcissement mineur des gabarits front-end (autocomplete / attributs des liens externes / TRACE) → **QID 86729, 150112, 150222, 150823**.

## 🏢 Hôte / Infrastructure — responsabilité opérationnelle CMI
- **OpenSSH :** mettre à jour et durcir le service SSH de l'hôte + restreindre l'accès d'administration. **[Élevé]**
  → **QID 42046** (CVE-2024-6387 « regreSSHion »), **38904** (CVE-2023-38408), **38919, 38968, 38928, 38984, 38999, 39008, 38915, 38909, 38900, 38903, 38979, 48259, 42017, 38047, 38050**.
- **Reverse proxy (nginx 1.20.1) :** mettre à jour ; ajouter HSTS, `server_tokens off`, forcer HTTP→HTTPS sur tous les vhosts, activer au démarrage.
  → CVE nginx : **QID 732383, 733935, 520123, 734036, 520124, 734037, 520125, 734246, 520176, 734327, 732378, 520029, 732963, 733929, 520128, 733936, 733939, 734248, 520178, 734250, 520177, 734251, 520180, 732377, 520126, 150247** ; durcissement : **530600** (HTTP/1.0), **38597**, **45433, 150731** (version).
- **Pare-feu hôte :** restreindre l'entrant au 443 (+ SSH d'administration) ; fermer les ports backend / d'administration.
  → **QID 82023, 152736, 45329, 48080, 42017**.
- **Certificat TLS :** renouvellement (expiration **octobre 2026**) et cohérence CN/SNI.
  → **QID 38170** (CN), **38600** (expiration), **86002, 38116, 38291, 38704, 38706, 38718, 42350, 48340** (inventaire SSL).
- **Hygiène de l'hôte :** retirer tout outillage non applicatif de l'hôte ; maintenir la cadence de mises à jour.
  → **QID 48288** (serveur MCP détecté), **45017, 82063, 82038, 82040, 82045, 82046, 82048, 82056**.

## À noter pour l'ASV (documentation)
- **Faux positifs** : les QID CVE nginx ci-dessus portent sur des modules **non activés** dans notre configuration → à **contester** après mise à jour du reverse proxy.
- **~44 constats informatifs acceptés** (bannières, pages par défaut, empreinte réseau) → **QID 12230, 13910, 48118, 86565, 86672, 150009, 150010, 150020, 150021, 45038, 45426, 6, 45312, 150028** (liste complète disponible sur demande).

Nous sommes en bonne voie côté applicatif et prêts à convenir d'une **fenêtre de remédiation conjointe** afin que les changements hôte et applicatifs soient déployés ensemble, en vue d'un nouveau scan propre.

Cordialement,
**[Votre nom]**
Équipe Plateforme B3G
