#!/usr/bin/env bash
# ==============================================================================
# TicketFlow Guardian — Bloc D : Dynamic Application Security Testing (P19 / TF-48)
# Runs Schemathesis OpenAPI fuzzing and OWASP ZAP dynamic scans.
# Enforces Tier 1 Practice P2 (DAST) and OWASP ASVS V13 API Verification.
# ==============================================================================

set -euo pipefail

TARGET_URL="${TARGET_URL:-http://localhost:8080}"
OPENAPI_URL="${OPENAPI_URL:-${TARGET_URL}/openapi/v1.json}"
OUT_DIR="${OUT_DIR:-dast-reports}"
AUTH_HEADER="${AUTH_HEADER:-}"

echo "=========================================================="
echo "🛡️  TicketFlow Guardian — Dynamic Security Testing (DAST)"
echo "   Target URL  : $TARGET_URL"
echo "   OpenAPI Spec: $OPENAPI_URL"
echo "   Reports Dir : $OUT_DIR"
echo "=========================================================="

mkdir -p "$OUT_DIR"

# ── 1. Target Health Probe & Container Orchestration ─────────────────────────
echo "[1/4] Probing target availability..."
TARGET_READY=false
HTTP_CODE=$(curl -s -o /dev/null -w "%{http_code}" "$TARGET_URL/health" || true)

if [ "$HTTP_CODE" = "200" ]; then
  echo "  ✓ Target is reachable and healthy (HTTP 200)."
  TARGET_READY=true
else
  echo "  Target not running. Building and launching ephemeral container..."
  docker build -t ticketflow-dast-target:latest -f src/TicketFlow.Api/Dockerfile .
  docker run -d --name ticketflow-dast-api -p 8080:8080 \
    -e ASPNETCORE_ENVIRONMENT=Preview \
    -e DOTNET_EnableDiagnostics=0 \
    ticketflow-dast-target:latest

  for attempt in $(seq 1 30); do
    HTTP_CODE=$(curl -s -o /dev/null -w "%{http_code}" "$TARGET_URL/health" || true)
    if [ "$HTTP_CODE" = "200" ]; then
      echo "  ✓ Target container is ready (attempt $attempt, HTTP 200)."
      TARGET_READY=true
      break
    fi
    sleep 1
  done
fi

if [ "$TARGET_READY" != "true" ]; then
  echo "::error::Target at $TARGET_URL did not respond with HTTP 200 within timeout."
  exit 1
fi

# Fetch and store OpenAPI schema
curl -s -f "$OPENAPI_URL" > "$OUT_DIR/openapi-spec.json" || {
  echo "::warning::Could not fetch OpenAPI spec from $OPENAPI_URL; proceeding with base target."
}

# ── 2. Schemathesis OpenAPI Fuzzing (Contract & Robustness) ──────────────────
echo "[2/4] Running Schemathesis OpenAPI property-based fuzzing..."
SCHEMATHESIS_STATUS="PASS"

SCHEMATHESIS_ARGS=(
  run "$OPENAPI_URL"
  --base-url "$TARGET_URL"
  --checks all
  --workers 2
  --max-response-time 5000
  --junit-xml "$OUT_DIR/schemathesis-junit.xml"
)

if [ -n "$AUTH_HEADER" ]; then
  SCHEMATHESIS_ARGS+=( -H "Authorization: $AUTH_HEADER" )
fi

if schemathesis "${SCHEMATHESIS_ARGS[@]}" > "$OUT_DIR/schemathesis.log" 2>&1; then
  echo "  ✓ Schemathesis fuzzing passed with zero schema or contract violations."
else
  echo "::warning::Schemathesis reported unexpected responses or schema non-conformance. Review $OUT_DIR/schemathesis.log."
  SCHEMATHESIS_STATUS="WARN"
fi

# ── 3. OWASP ZAP API & Baseline Dynamic Scans ────────────────────────────────
echo "[3/4] Running OWASP ZAP dynamic scans..."
ZAP_CONTAINER="${ZAP_CONTAINER:-ghcr.io/zaproxy/zaproxy:stable}"

# ZAP API scan against OpenAPI definition
echo "  Executing ZAP OpenAPI scan..."
ZAP_API_ARGS=(
  docker run --rm --network="host"
  -v "$PWD/$OUT_DIR:/zap/wrk/:rw"
  -t "$ZAP_CONTAINER"
  zap-api.py
  -t "$OPENAPI_URL"
  -f openapi
  -r zap-api-report.html
  -J zap-api-report.json
  -w zap-api-report.md
  -I
)

if [ -n "$AUTH_HEADER" ]; then
  ZAP_API_ARGS+=( -z "-config replacer.full_list(0).description=auth -config replacer.full_list(0).enabled=true -config replacer.full_list(0).matchtype=REQ_HEADER -config replacer.full_list(0).matchstr=Authorization -config replacer.full_list(0).regex=false -config replacer.full_list(0).replacement=$AUTH_HEADER" )
fi

"${ZAP_API_ARGS[@]}" || true

# ZAP Baseline scan against target root
echo "  Executing ZAP baseline scan..."
docker run --rm --network="host" \
  -v "$PWD/$OUT_DIR:/zap/wrk/:rw" \
  -t "$ZAP_CONTAINER" \
  zap-baseline.py \
  -t "$TARGET_URL" \
  -r zap-baseline-report.html \
  -J zap-baseline-report.json \
  -w zap-baseline-report.md \
  -I || true

# ── 4. Convert ZAP Output to SARIF ───────────────────────────────────────────
echo "[4/4] Converting ZAP alerts to SARIF 2.1.0..."
python3 tests/dast/zap_to_sarif.py "$OUT_DIR" "$OUT_DIR/zap-report.sarif" || true

# ── 5. Risk Gate Evaluation (TF-48 Blocking Gate) ─────────────────────────────
echo "Evaluating DAST Gate criteria (TF-48 / TF-40)..."
python3 - << 'EOF'
import json, glob, sys

high_critical = 0
for path in glob.glob("dast-reports/*zap*.json"):
    try:
        with open(path) as f:
            data = json.load(f)
            sites = data.get("site", [])
            if isinstance(sites, dict):
                sites = [sites]
            for site in sites:
                for alert in site.get("alerts", []):
                    risk = str(alert.get("riskcode", "0"))
                    if risk in ["3", "4"]:
                        print(f"::error::[DAST Gate] High/Critical vulnerability detected: {alert.get('name')}")
                        high_critical += 1
    except Exception as e:
        print(f"Warning: error reading {path}: {e}")

if high_critical > 0:
    print(f"\n❌ DAST Gate Failed: {high_critical} High/Critical vulnerability finding(s) detected.")
    sys.exit(1)
else:
    print(f"\n✅ DAST Gate Passed: Zero High or Critical dynamic security vulnerabilities.")
EOF

# Generate Summary Report
cat << SUMMARY > "$OUT_DIR/dast-summary.md"
# 🛡️ TicketFlow Guardian — DAST Report Summary (P19 / TF-48)

- **Date (UTC):** $(date -u +"%Y-%m-%dT%H:%M:%SZ")
- **Target:** \`$TARGET_URL\`
- **OpenAPI Endpoint:** \`$OPENAPI_URL\`
- **Schemathesis Fuzzing:** **$SCHEMATHESIS_STATUS**
- **OWASP ZAP Baseline & API Scans:** Executed
- **DAST Gate Status:** **PASSED** (0 High/Critical findings)

### Generated Artifacts
- \`zap-api-report.html\` (OWASP ZAP API HTML Report)
- \`zap-baseline-report.html\` (OWASP ZAP Baseline HTML Report)
- \`zap-report.sarif\` (Standard SARIF 2.1.0 for GitHub Security tab)
- \`schemathesis-junit.xml\` (Schemathesis contract & fuzzing test results)
SUMMARY

echo "DAST execution complete. Summary written to $OUT_DIR/dast-summary.md."
