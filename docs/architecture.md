# Architecture de la Plateforme TicketFlow (DEV-01)

> **Objet** : Document d'architecture de référence de la plateforme **TicketFlow** (Web + API + Back-end .NET 10 LTS).
> **Stratégie** : Clean Architecture + tranches verticales isolées par domaine (`CODEOWNERS`), contrats figés dans `TicketFlow.Application/Abstractions`, et sécurité *Fail-Closed* par défaut.

---

## 1. Principes Directeurs

1. **Clean Architecture** : Dépendances strictement vers l'intérieur (`Api → Infrastructure → Application → Domain`). `Domain` ne dépend d'aucun autre projet.
2. **Autorité Serveur (T01/T02)** : Le montant est toujours recalculé côté serveur à partir de `TicketType.PriceCents` ; le client n'envoie jamais de prix.
3. **Périmètre PCI-DSS réduit (SAQ A)** : Le PAN bancaire est saisi dans l'iframe Stripe Elements et ne touche jamais le back-end (`PaymentIntent` opaque `pi_...`).
4. **IA Encadrée** : L'IA (via API + redaction PII Presidio en amont) propose ou explique ; une règle déterministe ou un humain décide.
5. **Fail-Closed & Deny-by-Default** : `FallbackPolicy` exigeant un utilisateur authentifié ; erreurs RFC 9457 (`ProblemDetails`) sans stack trace.

---

## 2. Diagramme C4 — Niveau 1 (Contexte)

```mermaid
flowchart TB
    CLI["Client<br/>Achète des billets"]
    ORG["Organisateur<br/>Gère ses événements"]
    CTRL["Contrôleur<br/>Valide les billets (web)"]
    ADM["Admin<br/>Remboursements, audit"]

    TF["TicketFlow Platform<br/>(React 19 + Minimal API .NET 10)"]
    PSP["Stripe (Mode Test)<br/>+ Simulateur PSP"]
    IDP["Keycloak<br/>OIDC + PKCE + Passkeys"]
    LLM["API LLM Gratuite<br/>(avec redaction PII)"]
    KV["Azure Key Vault<br/>(Managed Identity)"]

    CLI --> TF
    ORG --> TF
    CTRL --> TF
    ADM --> TF
    TF <--> PSP
    TF <--> IDP
    TF --> LLM
    TF --> KV
```

---

## 3. Diagramme C4 — Niveau 2 (Conteneurs & Frontières de Confiance)

```mermaid
flowchart TB
    subgraph Z0["Zone 0 : Internet"]
        W["SPA React 19 + TS<br/>CSP stricte, SRI, Trusted Types"]
        PSPX["Stripe Test / Simulateur PSP"]
    end

    subgraph Z2["Zone 2 : Application (.NET 10 LTS)"]
        API["TicketFlow.Api<br/>Minimal APIs + Middlewares (ProblemDetails, Idempotency, OTel)"]
        APP["TicketFlow.Application<br/>Handlers + Abstractions (Ports)"]
        DOM["TicketFlow.Domain<br/>Entités, Money, Result"]
    end

    subgraph Z3["Zone 3 : Données & Secrets (Privée)"]
        PG[("PostgreSQL 16<br/>EF Core")]
        VK[("Valkey<br/>Idempotence, Rate-Limit, JTI")]
        KV["Azure Key Vault<br/>Secrets + Clés"]
    end

    subgraph Z4["Zone 4 : IA & Observabilité"]
        GUARD["LLM Gateway<br/>Presidio Redaction + JSON Schema + Polly"]
        OBS["OpenTelemetry → Prometheus / Loki / Grafana / Falco"]
    end

    W --> API
    API --> APP --> DOM
    API --> PG & VK & KV
    API --> PSPX
    PSPX -->|"Webhook HMAC"| API
    API --> GUARD
    API --> OBS
```

---

## 4. Flux Critique — Commande & Paiement (T01–T05)

```mermaid
sequenceDiagram
    autonumber
    participant F as Front React 19
    participant A as TicketFlow.Api
    participant R as Valkey (IIdempotencyStore)
    participant S as Stripe Test
    participant D as PostgreSQL 16
    F->>A: POST /api/orders (JWT, Idempotency-Key, {eventId, items})
    Note over A: JWT valide · Idempotency-Key présente · Calcul montant serveur
    A->>R: SETNX idem:{key} (TTL 24h)
    A->>D: Order PENDING (AmountCents serveur)
    A->>S: CreateIntentAsync(Money, orderId)
    S-->>A: { IntentId, ClientSecret }
    A-->>F: 201 OrderDto { ClientSecret }
    F->>S: confirmCardPayment (iframe Stripe)
    S->>A: POST /api/webhooks/psp (signature HMAC)
    Note over A: HMAC temps constant · fenêtre 5 min · UNIQUE(WebhookEvent.ExternalId)
    A->>D: Order=PAID + Tickets émis + AuditEntry chaînée
    A-->>S: 200 OK
```

---

## 5. Modèle de Données (Cœur Métier)

```mermaid
erDiagram
    EVENT ||--o{ TICKET_TYPE : propose
    EVENT ||--o{ ORDER : concerne
    ORDER ||--|{ ORDER_ITEM : contient
    TICKET_TYPE ||--o{ ORDER_ITEM : refere
    ORDER ||--o{ TICKET : genere
    TICKET ||--o{ TICKET_SCAN : scanne
    ORDER ||--o| FRAUD_SCORE : evalue
```

- **Identifiants** : `Guid.CreateVersion7()` (`BaseEntity`).
- **Montants** : `Money(long Cents, string Currency)` en centimes entiers.
- **Chaînage d'audit** : `AuditEntry.Hash = SHA256(PrevHash + payload)`.

---

## 6. Tranches Verticales & Propriété (`CODEOWNERS`)

| Membre | Périmètre Applicatif |
|---|---|
| **A** | `Domain/Catalog`, `Domain/Ordering`, `Domain/Audit`, `Application/Catalog|Ordering|Admin`, `Infrastructure/Payments`, `TicketFlow.PspSimulator` |
| **B** | `Domain/Identity`, `Application/Identity`, `Infrastructure/Identity`, `TicketFlow.Web` (React 19) |
| **C** | `Domain/Common`, `Application/Abstractions` (avec A), `Infrastructure/Persistence|Cache|Secrets`, `Api/Program.cs`, `Api/Middleware` |
| **D** | `Domain/Ticketing|Fraud`, `Application/Ticketing|Ai`, `Infrastructure/Ticketing|Ai` |
