#!/usr/bin/env bash
# ==============================================================================
# TicketFlow Guardian — Bloc L : Authenticated OWASP ZAP Full Scan (DEV-33)
# Runs an authenticated OWASP ZAP full scan (zap-full-scan.py) against an
# authorized staging environment and generates an HTML + JSON + SARIF report.
# Never hardcode credentials or scan production/unauthorized targets.
# ==============================================================================

set -euo pipefail

TARGET_URL="${TARGET_URL:-}"
OUT_DIR="${OUT_DIR:-dast-authenticated-reports}"
ZAP_CONTAINER="${ZAP_CONTAINER:-ghcr.io/zaproxy/zaproxy:stable}"

if [ -z "$TARGET_URL" ]; then
  echo "::error::TARGET_URL is required (authorized staging URL, e.g. https://app-ticketflow-dev.azurewebsites.net)."
  exit 1
fi

case "$TARGET_URL" in
  *prod*|*production*)
    echo "::error::Refusing to run DAST against a production URL ($TARGET_URL)."
    exit 1
    ;;
esac

mkdir -p "$OUT_DIR"

echo "=========================================================="
echo "TicketFlow Guardian — Authenticated ZAP DAST (DEV-33)"
echo "  Target URL : $TARGET_URL"
echo "  Reports Dir: $OUT_DIR"
echo "=========================================================="

# ── 1. Acquire OIDC Bearer Token (Never log token or credentials) ────────────
BEARER_TOKEN="${DAST_BEARER_TOKEN:-}"
if [ -z "$BEARER_TOKEN" ]; then
  if [ -z "${KEYCLOAK_TOKEN_URL:-}" ] || [ -z "${DAST_CLIENT_ID:-}" ] || [ -z "${DAST_USERNAME:-}" ] || [ -z "${DAST_PASSWORD:-}" ]; then
    echo "::error::Set DAST_BEARER_TOKEN or (KEYCLOAK_TOKEN_URL, DAST_CLIENT_ID, DAST_USERNAME, DAST_PASSWORD)."
    exit 1
  fi

  echo "[1/4] Requesting OIDC access token from Keycloak (credentials masked)..."
  TOKEN_RESPONSE=$(curl -sS -f -X POST "$KEYCLOAK_TOKEN_URL" \
    -H "Content-Type: application/x-www-form-urlencoded" \
    --data-urlencode "grant_type=password" \
    --data-urlencode "client_id=$DAST_CLIENT_ID" \
    --data-urlencode "username=$DAST_USERNAME" \
    --data-urlencode "password=$DAST_PASSWORD")

  BEARER_TOKEN=$(python3 -c 'import json,sys; print(json.load(sys.stdin).get("access_token",""))' <<< "$TOKEN_RESPONSE")
  unset TOKEN_RESPONSE

  if [ -z "$BEARER_TOKEN" ]; then
    echo "::error::Failed to obtain OIDC access token for authenticated DAST."
    exit 1
  fi
  echo "  ✓ OIDC access token acquired."
else
  echo "[1/4] Using pre-provisioned DAST_BEARER_TOKEN (value masked)."
fi

# ── 2. Probe Staging Health & Authenticated Endpoint ──────────────────────────
echo "[2/4] Verifying staging target health and authenticated access..."
HEALTH_CODE=$(curl -s -o /dev/null -w "%{http_code}" "$TARGET_URL/health" || true)
if [ "$HEALTH_CODE" != "200" ]; then
  echo "::error::Staging health check at $TARGET_URL/health returned HTTP $HEALTH_CODE."
  exit 1
fi

ME_CODE=$(curl -s -o /dev/null -w "%{http_code}" -H "Authorization: Bearer $BEARER_TOKEN" "$TARGET_URL/api/me" || true)
echo "  ✓ /health -> HTTP $HEALTH_CODE | /api/me (authenticated) -> HTTP $ME_CODE"

# ── 3. Authenticated OWASP ZAP Full Scan (HTML + JSON + MD) ──────────────────
echo "[3/4] Running OWASP ZAP authenticated full scan..."
ZAP_REPLACER="-config replacer.full_list(0).description=oidc-auth -config replacer.full_list(0).enabled=true -config replacer.full_list(0).matchtype=REQ_HEADER -config replacer.full_list(0).matchstr=Authorization -config replacer.full_list(0).regex=false -config replacer.full_list(0).replacement=\"Bearer $BEARER_TOKEN\""

docker run --rm --network="host" \
  -v "$PWD/$OUT_DIR:/zap/wrk/:rw" \
  -t "$ZAP_CONTAINER" \
  zap-full-scan.py \
  -t "$TARGET_URL" \
  -r zap-authenticated-report.html \
  -J zap-authenticated-report.json \
  -w zap-authenticated-report.md \
  -z "$ZAP_REPLACER" \
  -I || true

unset BEARER_TOKEN

# ── 4. Convert to SARIF & Evaluate High/Critical Gate ────────────────────────
echo "[4/4] Converting alerts to SARIF and evaluating risk gate..."
python3 tests/dast/zap_to_sarif.py "$OUT_DIR" "$OUT_DIR/zap-authenticated.sarif" || true

python3 - "$OUT_DIR/zap-authenticated-report.json" << 'EOF'
import json, sys
from pathlib import Path

report_path = Path(sys.argv[1])
if not report_path.exists():
    print(f"::error::Expected ZAP JSON report not found at {report_path}")
    sys.exit(1)

data = json.loads(report_path.read_text(encoding="utf-8"))
sites = data.get("site", [])
if isinstance(sites, dict):
    sites = [sites]

high_critical = 0
for site in sites:
    for alert in site.get("alerts", []):
        if str(alert.get("riskcode", "0")) in ("3", "4"):
            print(f"::error::[DEV-33 DAST Gate] High/Critical finding: {alert.get('name')}")
            high_critical += 1

if high_critical > 0:
    print(f"DEV-33 Authenticated DAST Gate FAILED ({high_critical} High/Critical findings).")
    sys.exit(1)

print("DEV-33 Authenticated DAST Gate PASSED (0 High/Critical findings).")
EOF
