# Dynamic Application Security Testing (DAST) — TicketFlow Guardian

## Purpose & Overview

Dynamic Application Security Testing (DAST) represents Tier 1 Practice **P2** in the TicketFlow DevSecOps pipeline and fulfills Jira tickets **TF-48** (*Scan DAST OWASP ZAP authentifié + fuzzing Schemathesis*) and **TF-40** (*OWASP ZAP baseline en mode audit*).

DAST exercises the compiled and executing TicketFlow API at runtime, treating the application as a black-box or gray-box service to detect security misconfigurations, broken access controls, sensitive data leakage, unhandled exceptions, and API contract violations before deployment to production.

---

## Architecture & Tooling

The DAST architecture combines two complementary dynamic verification engines:

1. **OWASP ZAP (Zed Attack Proxy):**
   - **Baseline Scan (`zap-baseline.py`):** Actively verifies passive security headers (HSTS, CSP, X-Content-Type-Options, Cache-Control), CORS behavior, information leakage, and insecure server tokens.
   - **OpenAPI Dynamic Scan (`zap-api.py`):** Ingests the live `/openapi/v1.json` definition, automatically discovering all endpoints, methods, and parameters to conduct targeted dynamic injection, method abuse, and parameter tampering tests.
2. **Schemathesis:**
   - **Property-Based API Fuzzing:** Reads `/openapi/v1.json` and dynamically generates hundreds of conformant and edge-case request payloads (boundary values, unexpected types, malformed strings, null bytes).
   - **Contract & Robustness Verification:** Verifies that no input results in unhandled server exceptions (HTTP 500s), that all returned status codes conform to the OpenAPI schema specification, and that response content types match declared formats.
3. **SARIF 2.1.0 Converter (`tests/dast/zap_to_sarif.py`):**
   - Normalizes ZAP dynamic alert findings into OASIS SARIF 2.1.0 format.
   - Automatically uploaded to GitHub Advanced Security / Security tab via `github/codeql-action/upload-sarif`.

---

## Execution Modes

### 1. Pull Request Ephemeral Preview Mode (TF-40 Audit Baseline)
- **Target:** Ephemeral Docker container running `TicketFlow.Api` built from the PR's exact commit SHA on port 8080 (`ASPNETCORE_ENVIRONMENT=Preview`).
- **Health Checks:** Probes `/health` and `/health/readiness` before commencing tests.
- **Rules:** Audit baseline mode runs without failing on informational or minor warning headers, but enforces a strict blocking gate if any **High** or **Critical** vulnerability is uncovered (TF-48).

### 2. Main / Staging Deployment Mode (TF-48 Authenticated Scan)
- **Target:** Staging environment (`https://app-ticketflow-dev.azurewebsites.net`) or local compose network with Keycloak IAM.
- **Authentication:** Injects OpenID Connect JWT bearer tokens obtained from the Keycloak `ticketflow` realm (via test user credentials or client credentials) using the HTTP `Authorization: Bearer <token>` replacer.
- **Coverage:** Scans both public endpoints (`/health`, `/openapi/v1.json`) and protected business APIs requiring role-based authorization (Admin, Organizer, Customer).

---

## Pipeline Integration (`guardian.yml`)

The `dast` job is placed in `.github/workflows/guardian.yml` following `deploy-staging`:

- **Permissions:** Minimal privilege model (`contents: read`, `security-events: write`).
- **Supply Chain Security:** All runner dependencies and GitHub Actions are SHA-pinned.
- **Artifacts Uploaded:**
  - `zap-api-report.html` & `zap-baseline-report.html` (interactive HTML reports)
  - `zap-report.sarif` (GitHub Security tab integration)
  - `schemathesis-junit.xml` (JUnit test report for CI dashboards)
  - `dast-summary.md` (Markdown executive summary)

---

## OWASP ASVS & Security Coverage

| Security Practice / ASVS Requirement | DAST Control Mechanism |
| :--- | :--- |
| **ASVS V13.1 — API Architectural Security** | Schemathesis validates contract conformity, content-type negotiation, and input bounds. |
| **ASVS V13.2 — Input & Communication Security** | Schemathesis fuzzes parameters with edge-case characters and boundary conditions. |
| **ASVS V14.4 — HTTP Security Headers** | OWASP ZAP validates strict HSTS, CSP, X-Frame-Options, and nosniff directives. |
| **ASVS V7 — Error Handling & Logging** | ZAP & Schemathesis verify that error conditions produce RFC 7807 `ProblemDetails` and never leak stack traces. |
| **OWASP A01:2021 — Broken Access Control** | Authenticated ZAP scans test endpoint authorization policies and invalid token handling. |
| **OWASP A05:2021 — Security Misconfiguration** | Detects exposed debug endpoints, default configurations, or unhandled HTTP verbs. |

---

## Local Execution & Developer Guide

To execute the DAST suite locally against a running API instance:

```bash
# Ensure target API is running on http://localhost:8080
export TARGET_URL="http://localhost:8080"
export OPENAPI_URL="http://localhost:8080/openapi/v1.json"

# Run DAST suite
./tests/dast/run-dast.sh
```

Reports will be generated under `dast-reports/`.

---

## Bloc L — Authenticated Staging Full Scan (`DEV-33`)

For final staging validation (`DEV-33`), use [`tests/dast/run-authenticated-dast.sh`](../tests/dast/run-authenticated-dast.sh), which runs `zap-full-scan.py` against an authorized staging URL with an OIDC Bearer token and produces an interactive HTML report (`zap-authenticated-report.html`), JSON report, and SARIF 2.1.0 file:

```bash
export TARGET_URL="https://app-ticketflow-dev.azurewebsites.net"
export DAST_BEARER_TOKEN="<short-lived-oidc-access-token>"
./tests/dast/run-authenticated-dast.sh
```

- Refuses to run if `TARGET_URL` is missing or matches a production host.
- Masks tokens and credentials in all console logs.
- Enforces a blocking gate on High/Critical findings (`riskcode` 3 or 4).
