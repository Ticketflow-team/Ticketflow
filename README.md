# TicketFlow

Plateforme de billetterie evenementielle construite avec ASP.NET Core (.NET 10), dont le sujet reel
est la **chaine DevSecOps** qui l'entoure : portes de securite basees sur le risque (EPSS, CISA KEV,
atteignabilite, VEX), durcissement de la chaine d'approvisionnement logicielle, detection de secrets,
et tracabilite inviolable des actions sensibles.

L'application implemente un parcours metier complet et securise de bout en bout : catalogue public,
panier avec montant recalcule cote serveur, paiement Stripe (PaymentIntent + webhooks reconcilies),
billets a QR signe rotatif, back-office d'administration (remboursement protege par role) et journal
d'audit chaine par hash.

---

## Table des matieres

1. [Vue d'ensemble](#vue-densemble)
2. [Architecture](#architecture)
3. [Pile technique](#pile-technique)
4. [Structure du depot](#structure-du-depot)
5. [Prerequis](#prerequis)
6. [Installation](#installation)
7. [Configuration](#configuration)
8. [Build](#build)
9. [Execution](#execution)
10. [Tests](#tests)
11. [Contraintes de build et qualite](#contraintes-de-build-et-qualite)
12. [Chaine DevSecOps et securite](#chaine-devsecops-et-securite)
13. [API : points d'entree principaux](#api--points-dentree-principaux)
14. [Conventions de contribution](#conventions-de-contribution)
15. [Documentation complementaire](#documentation-complementaire)
16. [Equipe](#equipe)
17. [Licence](#licence)

---

## Vue d'ensemble

TicketFlow est un projet pedagogique dont l'objectif est de demontrer une integration **Security by Design**
et **Shift Left Security** dans un cycle de developpement reel. Le code applicatif sert de support concret a
une pipeline de securite mature : chaque fonctionnalite metier est livree avec ses tests, ses controles de
securite et sa documentation.

Principe directeur, rappele dans [`SECURITY.md`](SECURITY.md) : **l'IA propose, une regle serveur ou un humain
decide**. Les decisions sensibles (prix, paiement, remboursement, acces) sont toujours arbitrees cote serveur,
jamais dictees par le client.

Caracteristiques transverses :

- **Integrite financiere** : les montants sont recalcules cote serveur a partir du catalogue ; le client ne
  transmet jamais de prix. Les ecritures financieres exigent un en-tete `Idempotency-Key`.
- **Authentification deny-by-default** : tout point d'entree exige une identite authentifiee sauf exception
  explicite (`AllowAnonymous`). Autorisation par policies de role (client, organizer, controller, admin).
- **Tracabilite inviolable** : les transitions sensibles sont inscrites dans un journal d'audit chaine par hash,
  verifiable.

---

## Architecture

Le projet applique une **architecture en couches (Clean Architecture)** avec une direction de dependance
stricte, verifiee en revue (Definition of Done). Les couches internes ne connaissent jamais les couches
externes ; les dependances provider-specifiques (Npgsql, Stripe, Valkey) sont confinees dans Infrastructure
derriere des **ports** declares dans Application.

```mermaid
flowchart TD
    Api["TicketFlow.Api (hote Minimal API)"]
    Infra["TicketFlow.Infrastructure (acces donnees, PSP, cache, identite)"]
    App["TicketFlow.Application (cas d'usage, ports)"]
    Domain["TicketFlow.Domain (entites metier, regles, aucune dependance)"]

    Api --> Infra
    Api --> App
    Infra --> App
    Infra --> Domain
    App --> Domain
```

Regles de dependance :

- `TicketFlow.Domain` ne depend d'**aucun** autre projet (entites, machines a etats, invariants metier).
- `TicketFlow.Application` depend uniquement de Domain (cas d'usage et ports / interfaces).
- `TicketFlow.Infrastructure` depend de Application et Domain (implementations des ports : EF Core,
  Stripe, Valkey, Keycloak, audit).
- `TicketFlow.Api` depend de Application et Infrastructure ; il ne reference **pas** Domain directement.
- `TicketFlow.Guardian` est un outil console autonome d'enrichissement de risque, independant des projets web.

Projets de la solution :

| Projet | Role |
|---|---|
| `src/TicketFlow.Domain` | Entites metier (Event, Order, Ticket, Money, AuditEntry), regles et machines a etats. Aucune dependance. |
| `src/TicketFlow.Application` | Cas d'usage (handlers), DTO de contrats, et ports (`IPaymentGateway`, `IAppDbContext`, `IAuditLog`, `IAuditChainVerifier`, `ICurrentUser`, ...). |
| `src/TicketFlow.Infrastructure` | Implementations : EF Core + PostgreSQL, cache Valkey, passerelle Stripe + simulateur, identite Keycloak, journal d'audit chaine. |
| `src/TicketFlow.Api` | Hote Minimal API (`Program.cs`), modules verticaux, middlewares (idempotence, rate limiting, ProblemDetails fail-closed), observabilite. |
| `src/TicketFlow.Guardian` | Console d'enrichissement de risque (EPSS, CISA KEV, atteignabilite) et generation de BOM / rapport de conformite. |
| `src/TicketFlow.PspSimulator` | Console « faux PSP » produisant des webhooks valides / forges / expires pour la demonstration. |
| `src/TicketFlow.Web` | Frontend SPA (React 19 + TypeScript + Vite), PKCE, CSP / SRI / Trusted Types, integration Stripe SAQ-A. |
| `tests/TicketFlow.Domain.Tests` | Tests unitaires du domaine (xUnit). |
| `tests/TicketFlow.Integration.Tests` | Tests d'integration (xUnit) contre PostgreSQL / Valkey reels, avec skip automatique si indisponibles. |

---

## Pile technique

| Domaine | Technologie |
|---|---|
| Runtime / langage | .NET 10, C# (nullable active, implicit usings) |
| API | ASP.NET Core Minimal API |
| Persistance | Entity Framework Core + PostgreSQL 16 (Npgsql) |
| Cache / rate-limiting / denylist jti | Valkey 8 |
| Identite (IdP) | Keycloak 26 (OIDC / OAuth 2.1 / passkeys) |
| Paiement | Stripe (PaymentIntent, webhooks, remboursements) |
| Frontend | React 19, TypeScript, Vite, Tailwind CSS |
| Format de solution | `TicketFlow.slnx` (format solution XML) |
| Conteneur | Image finale .NET aspnet 10 « chiseled » non-root (UID 1654) |

---

## Structure du depot

```
.
├── src/
│   ├── TicketFlow.Api/              Hote Minimal API + modules + middlewares
│   ├── TicketFlow.Application/      Cas d'usage, contrats, ports
│   ├── TicketFlow.Domain/           Entites et regles metier
│   ├── TicketFlow.Infrastructure/   EF Core, Stripe, Valkey, Keycloak, audit
│   ├── TicketFlow.Guardian/         Console enrichissement risque + BOM
│   ├── TicketFlow.PspSimulator/     Console simulateur de webhooks PSP
│   └── TicketFlow.Web/              Frontend React / Vite
├── tests/
│   ├── TicketFlow.Domain.Tests/
│   └── TicketFlow.Integration.Tests/
├── docs/                            Architecture, DAST, DefectDojo, DoR/DoD, MFA, VEX
├── policies/                        Allowlist supply chain, regles Risk Gate / OPA
├── threat-model/                    Modele de menaces (STRIDE, references T##)
├── keycloak/                        Configuration de realm sanitisee
├── infra/                           Initialisation base, ressources d'infrastructure
├── scripts/                         Scripts utilitaires
├── .github/workflows/              guardian.yml (gate CI) + nightly.yml
├── docker-compose.dev.yml           PostgreSQL, Valkey, Keycloak (dev local)
├── Dockerfile                       Image conteneur durcie
├── Directory.Build.props            Contraintes de build globales
├── NuGet.config                     Source NuGet unique (anti dependency confusion)
├── CLAUDE.md / SECURITY.md / LICENSE
└── TicketFlow.slnx                  Fichier de solution
```

---

## Prerequis

- **.NET SDK 10** (`dotnet --version` doit renvoyer une version 10.x).
- **Docker** et **Docker Compose** (pour PostgreSQL, Valkey et Keycloak en local).
- **Node.js** (version LTS recente) et **npm** pour le frontend `TicketFlow.Web`.
- **pre-commit** (recommande) pour installer les hooks de securite locaux.
- Optionnel : **Stripe CLI** pour rejouer de vrais webhooks en local.

---

## Installation

```bash
# 1. Cloner le depot
git clone <url-du-depot> Ticketflow
cd Ticketflow

# 2. Preparer les variables d'environnement
cp .env.example .env
# Editer .env et renseigner PG_PASSWORD, KC_ADMIN_PASSWORD, etc.
# Les vraies valeurs se partagent via un gestionnaire de secrets (Bitwarden), jamais dans Git.

# 3. Demarrer les dependances locales (PostgreSQL 5432, Valkey 6379, Keycloak 8080)
docker compose -f docker-compose.dev.yml up -d

# 4. Restaurer les dependances .NET (mode verrouille, comme en CI)
dotnet restore --locked-mode

# 5. Installer les hooks de securite (recommande)
pre-commit install
```

Les trois services sont lies a `127.0.0.1` uniquement. La base `keycloak` est creee automatiquement au
premier demarrage par `infra/init-db.sql`.

---

## Configuration

Les secrets ne sont **jamais** commites. `.env` est ignore par Git ; en staging / production, les secrets
proviennent d'Azure Key Vault via Managed Identity.

Variables du fichier `.env` (voir `.env.example`) :

| Variable | Usage |
|---|---|
| `PG_USER` / `PG_PASSWORD` | Identifiants PostgreSQL (partages avec Keycloak). |
| `KC_ADMIN` / `KC_ADMIN_PASSWORD` | Compte administrateur de la console Keycloak. |
| `LLM_API_KEY` / `LLM_MODEL` | Cle et modele de l'API LLM externe (fonctionnalites IA). Ne jamais mettre de vraie cle ici. |

Configuration applicative lue par l'API (variables d'environnement ou configuration .NET) :

| Cle | Usage |
|---|---|
| `ConnectionStrings__Default` | Chaine de connexion PostgreSQL. **Requise** pour activer la persistance (sinon l'API demarre en squelette : seul `/health` repond). |
| `ConnectionStrings__Cache` | Chaine de connexion Valkey (idempotence, rate-limiting, denylist jti). |
| `Stripe__SecretKey` | Cle secrete Stripe. Absente, la passerelle factice (`FakePaymentGateway`) est utilisee. |
| `Stripe__WebhookSecret` | Secret de verification des webhooks Stripe. |
| `Keycloak__*` | Authority, client public, audience, etc. pour la validation stricte des JWT. |

Exemple pour lancer l'API avec persistance et cache en local :

```bash
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=ticketflow;Username=ticketflow;Password=<PG_PASSWORD>"
export ConnectionStrings__Cache="localhost:6379"
```

---

## Build

```bash
# Build complet (les avertissements sont des erreurs : voir « Contraintes de build »)
dotnet build -c Release
```

Un build reussi affiche `0 Warning(s)` et `0 Error(s)`. Tout avertissement d'analyseur fait echouer la CI.

---

## Execution

### API

```bash
dotnet run --project src/TicketFlow.Api
```

- HTTP : `http://localhost:5145`
- HTTPS : `https://localhost:7250`
- Sante : `GET /health`, `/health/liveness`, `/health/readiness`
- Metriques Prometheus : `/metrics`
- Documentation OpenAPI exposee en environnement Development / Staging / Preview.

Sans `ConnectionStrings__Default` dans l'environnement, la persistance n'est pas enregistree (l'API reste un
squelette ou seul `/health` fonctionne) ; renseigner la chaine de connexion pour activer les points d'entree
metier.

### Frontend Web

```bash
cd src/TicketFlow.Web
npm install
npm run dev        # serveur de developpement Vite
npm run build      # build de production (tsc + vite)
npm run preview    # previsualisation du build
```

### Console Guardian (enrichissement de risque)

```bash
dotnet run --project src/TicketFlow.Guardian
```

Enrichit les resultats SCA avec EPSS, CISA KEV et atteignabilite, et alimente le Risk Gate / la generation
de BOM.

### Simulateur PSP (demonstration)

```bash
# Produit un webhook signe (valide / forge / expire) vers l'endpoint /webhooks/psp
dotnet run --project src/TicketFlow.PspSimulator -- --order <guid> --mode valid
dotnet run --project src/TicketFlow.PspSimulator -- --order <guid> --mode forged
```

---

## Tests

```bash
# Suite complete
dotnet test -c Release

# Charger la connexion aux dependances pour les tests d'integration
set -a; . ./.env; set +a
dotnet test -c Release

# Un test particulier par filtre
dotnet test --filter "FullyQualifiedName~Admin.RefundOrderTests"
```

- **`TicketFlow.Domain.Tests`** : tests unitaires purs du domaine (toujours executes).
- **`TicketFlow.Integration.Tests`** : tests contre PostgreSQL / Valkey reels, isoles par transaction annulee
  (rollback). Si la base n'est pas disponible (`ConnectionStrings__Default` ou `PG_USER` / `PG_PASSWORD`
  absents), ces tests se **skippent** automatiquement au lieu d'echouer.

---

## Contraintes de build et qualite

Ces contraintes sont imposees globalement dans [`Directory.Build.props`](Directory.Build.props) et verifiees
en CI. Elles font echouer le build si elles ne sont pas respectees :

- **`TreatWarningsAsErrors=true`** avec analyseurs Roslyn `latest-recommended` et `EnforceCodeStyleInBuild`.
  Zero avertissement est une exigence de merge (Definition of Done), pas une suggestion.
- **Lockfiles obligatoires** (`RestorePackagesWithLockFile=true`). Chaque projet possede un
  `packages.lock.json`. Apres tout ajout / changement de paquet, regenerer le lockfile (`dotnet restore`) et le
  commiter, sinon la CI (`dotnet restore --locked-mode`) echoue.
- **Source NuGet unique** epinglee a nuget.org via `packageSourceMapping` dans [`NuGet.config`](NuGet.config)
  (anti dependency confusion). Ne pas ajouter de source de paquets.
- **Audit NuGet** actif au niveau `low`, mode `all`. La CI echoue egalement si `dotnet list package --vulnerable`
  signale une vulnerabilite Critique / Haute.
- **Aucun secret dans les commits** : Gitleaks au pre-commit et en CI sur l'historique complet.

---

## Chaine DevSecOps et securite

Le workflow [`.github/workflows/guardian.yml`](.github/workflows/guardian.yml) est la **porte CI** : tous ses
jobs doivent etre verts pour merger. Les GitHub Actions sont **epinglees par SHA de commit**, jamais par tag.

Jobs principaux :

| Job | Objet |
|---|---|
| Workflow Security Audit | Analyse des workflows GitHub Actions (zizmor, actionlint). |
| Build & Test | Restore locked-mode, build `-warnaserror`, execution des tests. |
| Secret Scanning | Gitleaks sur l'historique complet. |
| SCA | OSV-Scanner + audit NuGet, enrichissement Guardian (EPSS / KEV / atteignabilite), export SARIF. |
| SAST | Semgrep CE + regles personnalisees bloquantes. |
| Container Security | Hadolint (lint Dockerfile) + Trivy (scan image). |
| BOM Generation | SBOM / CBOM / AIBOM (CycloneDX via Syft). |

Un second workflow `nightly.yml` execute des analyses planifiees.

**Risk Gate** (principe, voir `SECURITY.md` et `policies/`) : une modification est bloquee en cas de
presence dans CISA KEV, EPSS superieur ou egal a 0,1, vulnerabilite atteignable, ou CVSS superieur ou egal a 9
sans VEX signe.

Autres controles de securite integres au code :

- **Authentification stricte des JWT** (Keycloak) et **deny-by-default** : policy de secours exigeant un
  utilisateur authentifie ; policies de role explicites (`ClientOnly`, `OrganizerOnly`, `ControllerOnly`,
  `AdminOnly`) et autorisation par proprietaire de ressource.
- **Idempotence** obligatoire sur les ecritures financieres (middleware + cle propagee au PSP).
- **Webhooks PSP** verifies par signature HMAC a temps constant, fenetre temporelle et deduplication par
  identifiant d'evenement, reconciliation montant / devise fail-closed.
- **Billets QR** signes Ed25519 crypto-agile et rotatifs (anti-rejeu, anti-double-scan).
- **Journal d'audit chaine par hash** : chaque transition sensible est scellee a la precedente ; toute
  alteration est detectee via le point d'entree de verification.
- **Hooks pre-commit** ([`.pre-commit-config.yaml`](.pre-commit-config.yaml)) : Gitleaks, fichiers volumineux,
  cles privees, conflits de merge, espaces en fin de ligne.
- **Revue par un Code Owner** d'un domaine different, exigee par la Definition of Done
  ([`.github/CODEOWNERS`](.github/CODEOWNERS)).

---

## API : points d'entree principaux

| Methode et route | Acces | Description |
|---|---|---|
| `GET /api/auth/config` | Public | Metadonnees OIDC / PKCE non secretes pour la SPA. |
| `POST /api/auth/logout` | Authentifie | Revocation du jeton (denylist jti). |
| `GET /api/me` | Authentifie | Profil de l'utilisateur courant (identifiant, roles). |
| `GET /api/events` | Public | Catalogue des evenements et recherche. |
| `GET /api/events/{id}` | Public | Detail d'un evenement et de ses types de billets. |
| `GET /api/organizer/revenue` | Organizer | Revenus de l'espace organisateur. |
| `POST /api/orders` | Client | Creation de commande (montant recalcule serveur, Idempotency-Key requise). |
| `GET /api/orders` | Client | Commandes de l'utilisateur. |
| `GET /api/tickets/{id}/qr` | Authentifie | Jeton QR rotatif signe du billet. |
| `POST /api/tickets/validate` | Controller | Validation d'un billet (anti-double-scan). |
| `POST /webhooks/psp` | Signature PSP | Webhook de paiement (verifie, deduplique, reconcilie). |
| `POST /api/admin/orders/{id}/refund` | Admin | Remboursement back-office (via PSP, idempotent, fail-closed). |
| `GET /api/admin/audit/verify` | Admin | Verification de l'integrite du journal d'audit chaine. |
| `GET /health`, `/health/liveness`, `/health/readiness` | Public | Sante de l'application. |
| `GET /metrics` | Public | Metriques Prometheus. |

Toutes les erreurs suivent le format **ProblemDetails (RFC 9457)**, en mode fail-closed.

---

## Conventions de contribution

- **Un ticket = une branche = une Pull Request.** Tickets Jira `TF-XX` ; branches `feature/TF-XX-...`.
- **Commits** au format Conventional Commits avec le ticket, par exemple `feat(TF-21): ...`.
- **Zero avertissement** de build et **tests verts** avant merge (Definition of Done).
- **Revue de code** par un Code Owner d'un domaine different.
- **Lockfiles regeneres et commites** apres tout changement de dependance.
- **Ne jamais contourner une porte de securite** pour faire passer la CI ; corriger a la source.

Voir [`docs/definition-of-ready-and-done.md`](docs/definition-of-ready-and-done.md).

---

## Documentation complementaire

| Document | Contenu |
|---|---|
| [`docs/architecture.md`](docs/architecture.md) | Architecture detaillee. |
| [`docs/identity-mfa.md`](docs/identity-mfa.md) | Identite, OIDC / PKCE, MFA. |
| [`docs/dast-automation.md`](docs/dast-automation.md) | Automatisation DAST (OWASP ZAP). |
| [`docs/defectdojo-setup.md`](docs/defectdojo-setup.md) | Agregation des findings (DefectDojo). |
| [`docs/vex-signing.md`](docs/vex-signing.md) | Signature VEX. |
| [`docs/definition-of-ready-and-done.md`](docs/definition-of-ready-and-done.md) | Definition of Ready / Done. |
| [`SECURITY.md`](SECURITY.md) | Politique de securite et signalement. |
| [`CLAUDE.md`](CLAUDE.md) | Guide de travail sur le depot. |
| `threat-model/` | Modele de menaces (STRIDE, references `T##`). |

---

## Equipe

Repartition des responsabilites :

| Role | Perimetre |
|---|---|
| A — Product Owner | Domaine (Event / Order / Ticket / Money), commande et paiement Stripe, webhooks, simulateur PSP, back-office et audit chaine, assemblage du rapport. |
| B — Securite applicative | Authentification, identite, front, DAST. |
| C — DevSecOps / Cloud | Pipeline CI, cloud, chaine d'approvisionnement, supply chain hardening. |
| D — Developpement / IA | Billets QR rotatif signe, fonctionnalites IA par API (fraude, assistant, recommandation, pricing). |

---

## Licence

Voir le fichier [`LICENSE`](LICENSE).
