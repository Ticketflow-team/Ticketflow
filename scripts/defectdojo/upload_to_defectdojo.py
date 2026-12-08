#!/usr/bin/env python3
"""
TicketFlow Guardian — Bloc E : Automated DefectDojo Ingestion (P25 / TF-51).

Uploads SAST (Semgrep), SCA (OSV-Scanner), Container (Trivy), IaC (Checkov),
and DAST (OWASP ZAP SARIF) reports to DefectDojo via REST API v2
(/api/v2/reimport-scan/ or /api/v2/import-scan/) using Python standard library only.

Security controls:
- Strict URL validation (HTTPS required for remote hosts; HTTP restricted to localhost/127.0.0.1).
- Zero hardcoded credentials; API token read from DEFECTDOJO_API_KEY env var only.
- Secret redaction in all logs, exceptions, and generated manifest files.
- Idempotent reimport-scan with auto_create_context and close_old_findings.
"""

from __future__ import annotations

import argparse
import datetime
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid
from dataclasses import dataclass
from pathlib import Path
from typing import Any


@dataclass(frozen=True)
class ScanSpec:
    """Mapping between a pipeline report file and DefectDojo scan metadata."""

    stage: str
    filename: str
    scan_type: str
    test_title: str
    fallback_filename: str | None = None
    fallback_scan_type: str | None = None


DEFAULT_SCAN_SPECS: tuple[ScanSpec, ...] = (
    ScanSpec(
        stage="SAST",
        filename="semgrep.sarif",
        scan_type="SARIF",
        test_title="SAST - Semgrep CE & Custom Rules (P7)",
    ),
    ScanSpec(
        stage="SCA",
        filename="osv-report.sarif",
        scan_type="SARIF",
        test_title="SCA - OSV-Scanner (P8)",
    ),
    ScanSpec(
        stage="Container",
        filename="trivy-image.json",
        scan_type="Trivy Scan",
        test_title="Container - Trivy Image Scan (P10)",
        fallback_filename="trivy-image.sarif",
        fallback_scan_type="SARIF",
    ),
    ScanSpec(
        stage="IaC",
        filename="checkov.json",
        scan_type="Checkov Scan",
        test_title="IaC - Checkov Scan (P12)",
        fallback_filename="checkov.sarif",
        fallback_scan_type="SARIF",
    ),
    ScanSpec(
        stage="DAST",
        filename="zap-report.sarif",
        scan_type="SARIF",
        test_title="DAST - OWASP ZAP (P19)",
    ),
)

LOCAL_HOSTNAMES = frozenset({"localhost", "127.0.0.1", "::1"})


def validate_defectdojo_url(raw_url: str) -> str:
    """Validate and normalize the DefectDojo base URL (SSRF / transport protection)."""
    url = raw_url.strip()
    if not url:
        raise ValueError("DefectDojo URL must not be empty.")

    parsed = urllib.parse.urlparse(url)
    if parsed.scheme not in ("https", "http"):
        raise ValueError(f"Unsupported URL scheme '{parsed.scheme}'. Only https or local http is allowed.")

    if not parsed.netloc or not parsed.hostname:
        raise ValueError("DefectDojo URL must include a valid hostname.")

    if parsed.username or parsed.password:
        raise ValueError("DefectDojo URL must not embed credentials.")

    hostname = parsed.hostname.lower()
    if parsed.scheme == "http" and hostname not in LOCAL_HOSTNAMES:
        raise ValueError(
            f"Insecure HTTP is prohibited for non-local host '{hostname}'. Use HTTPS."
        )

    normalized_path = parsed.path.rstrip("/")
    return urllib.parse.urlunparse((parsed.scheme, parsed.netloc, normalized_path, "", "", ""))


def redact_secret(text: str, secret: str | None) -> str:
    """Ensure API key material never leaks into logs or error reports."""
    if not text:
        return text
    if secret:
        return text.replace(secret, "***REDACTED***")
    return text


def discover_reports(
    reports_dir: Path,
    scan_specs: tuple[ScanSpec, ...] = DEFAULT_SCAN_SPECS,
) -> list[dict[str, Any]]:
    """Discover valid JSON/SARIF report files under reports_dir without duplicates per stage."""
    discovered: list[dict[str, Any]] = []
    if not reports_dir.exists():
        return discovered

    for spec in scan_specs:
        candidates = [(spec.filename, spec.scan_type)]
        if spec.fallback_filename and spec.fallback_scan_type:
            candidates.append((spec.fallback_filename, spec.fallback_scan_type))

        for fname, scan_type in candidates:
            matches = sorted(p for p in reports_dir.rglob(fname) if p.is_file())
            if not matches:
                continue

            report_path = matches[0]
            try:
                content = report_path.read_text(encoding="utf-8")
                parsed_json = json.loads(content)
            except (OSError, UnicodeDecodeError, json.JSONDecodeError) as exc:
                discovered.append(
                    {
                        "stage": spec.stage,
                        "scan_type": scan_type,
                        "test_title": spec.test_title,
                        "file": str(report_path),
                        "valid": False,
                        "error": f"Invalid or unreadable JSON/SARIF: {exc}",
                    }
                )
                break

            discovered.append(
                {
                    "stage": spec.stage,
                    "scan_type": scan_type,
                    "test_title": spec.test_title,
                    "file": str(report_path),
                    "size_bytes": report_path.stat().st_size,
                    "findings_hint": _estimate_findings_count(parsed_json),
                    "valid": True,
                }
            )
            break

    return discovered


def _estimate_findings_count(data: Any) -> int:
    """Provide a lightweight non-authoritative count of findings in SARIF/JSON reports."""
    if not isinstance(data, dict):
        return 0
    if "runs" in data and isinstance(data["runs"], list):
        return sum(
            len(run.get("results", []))
            for run in data["runs"]
            if isinstance(run, dict) and isinstance(run.get("results"), list)
        )
    if "Results" in data and isinstance(data["Results"], list):
        return sum(
            len(r.get("Vulnerabilities", []))
            for r in data["Results"]
            if isinstance(r, dict) and isinstance(r.get("Vulnerabilities"), list)
        )
    if "results" in data and isinstance(data["results"], dict):
        failed = data["results"].get("failed_checks", [])
        return len(failed) if isinstance(failed, list) else 0
    return 0


def build_multipart_body(
    fields: dict[str, str],
    file_field_name: str,
    file_path: Path,
) -> tuple[bytes, str]:
    """Build a standard RFC 7578 multipart/form-data payload using stdlib only."""
    boundary = f"----TicketFlowBoundary{uuid.uuid4().hex}"
    parts: list[bytes] = []

    for name, value in fields.items():
        parts.append(f"--{boundary}\r\n".encode("utf-8"))
        parts.append(f'Content-Disposition: form-data; name="{name}"\r\n\r\n'.encode("utf-8"))
        parts.append(f"{value}\r\n".encode("utf-8"))

    file_bytes = file_path.read_bytes()
    parts.append(f"--{boundary}\r\n".encode("utf-8"))
    parts.append(
        f'Content-Disposition: form-data; name="{file_field_name}"; filename="{file_path.name}"\r\n'.encode(
            "utf-8"
        )
    )
    parts.append(b"Content-Type: application/json\r\n\r\n")
    parts.append(file_bytes)
    parts.append(b"\r\n")
    parts.append(f"--{boundary}--\r\n".encode("utf-8"))

    body = b"".join(parts)
    content_type = f"multipart/form-data; boundary={boundary}"
    return body, content_type


def upload_report(
    base_url: str,
    api_key: str,
    endpoint_mode: str,
    fields: dict[str, str],
    file_path: Path,
    timeout_seconds: int = 30,
) -> dict[str, Any]:
    """Upload a single scan report to DefectDojo API v2."""
    endpoint = "/api/v2/reimport-scan/" if endpoint_mode == "reimport" else "/api/v2/import-scan/"
    target_url = f"{base_url}{endpoint}"
    body, content_type = build_multipart_body(fields, "file", file_path)

    headers = {
        "Authorization": f"Token {api_key}",
        "Content-Type": content_type,
        "Accept": "application/json",
        "User-Agent": "TicketFlow-Guardian-P25/1.0",
    }

    req = urllib.request.Request(target_url, data=body, headers=headers, method="POST")
    try:
        with urllib.request.urlopen(req, timeout=timeout_seconds) as resp:
            raw_resp = resp.read().decode("utf-8", errors="replace")
            parsed = json.loads(raw_resp) if raw_resp.strip() else {}
            return {
                "status": "uploaded",
                "http_status": resp.status,
                "test_id": parsed.get("test"),
                "engagement_id": parsed.get("engagement_id"),
                "product_id": parsed.get("product_id"),
            }
    except urllib.error.HTTPError as err:
        err_body = err.read().decode("utf-8", errors="replace")
        safe_err = redact_secret(err_body, api_key)[:400]
        return {
            "status": "failed",
            "http_status": err.code,
            "error": f"HTTP {err.code}: {safe_err}",
        }
    except (urllib.error.URLError, TimeoutError, OSError) as err:
        safe_err = redact_secret(str(err), api_key)
        return {
            "status": "failed",
            "http_status": None,
            "error": safe_err,
        }


def build_scan_fields(
    report: dict[str, Any],
    product_name: str,
    product_type_name: str,
    engagement_name: str,
    branch_tag: str,
    commit_hash: str,
    build_id: str,
    minimum_severity: str,
    scan_date: str,
) -> dict[str, str]:
    """Build DefectDojo reimport/import form parameters."""
    return {
        "scan_type": report["scan_type"],
        "product_name": product_name,
        "product_type_name": product_type_name,
        "engagement_name": engagement_name,
        "test_title": report["test_title"],
        "auto_create_context": "true",
        "active": "true",
        "verified": "false",
        "close_old_findings": "true",
        "push_to_jira": "false",
        "minimum_severity": minimum_severity,
        "branch_tag": branch_tag,
        "commit_hash": commit_hash,
        "build_id": build_id,
        "scan_date": scan_date,
    }


def write_summary_markdown(manifest: dict[str, Any], md_path: Path) -> None:
    """Write a human-readable Markdown summary for CI logs and GitHub Step Summary."""
    lines = [
        "# DefectDojo Ingestion Report (P25 / TF-51)",
        "",
        f"- **Mode:** `{manifest['mode']}`",
        f"- **Product:** `{manifest['product_name']}`",
        f"- **Engagement:** `{manifest['engagement_name']}`",
        f"- **Branch / Commit:** `{manifest['branch_tag']}` (`{manifest['commit_hash'][:12]}`)",
        f"- **Timestamp (UTC):** {manifest['timestamp_utc']}",
        "",
        "| Stage | Scan Type | File | Findings Hint | Status |",
        "| :--- | :--- | :--- | ---: | :--- |",
    ]

    for item in manifest["results"]:
        fname = Path(item["file"]).name
        hint = item.get("findings_hint", 0)
        status = item.get("status", "unknown")
        lines.append(f"| {item['stage']} | {item['scan_type']} | `{fname}` | {hint} | **{status}** |")

    md_path.parent.mkdir(parents=True, exist_ok=True)
    md_path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def parse_args(argv: list[str] | None = None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="TicketFlow Guardian P25 — Automated DefectDojo ingestion tool"
    )
    parser.add_argument("--reports-dir", type=Path, default=Path("defectdojo-reports"))
    parser.add_argument("--product-name", default="TicketFlow Guardian")
    parser.add_argument("--product-type", default="Research and Development")
    parser.add_argument("--engagement-name", default="")
    parser.add_argument("--branch", default=os.environ.get("GITHUB_REF_NAME", "local"))
    parser.add_argument("--commit", default=os.environ.get("GITHUB_SHA", "local-dev"))
    parser.add_argument("--build-id", default=os.environ.get("GITHUB_RUN_ID", "local"))
    parser.add_argument("--minimum-severity", default="Info")
    parser.add_argument("--endpoint", choices=("reimport", "import"), default="reimport")
    parser.add_argument("--manifest-out", type=Path, default=Path("defectdojo-sync-manifest.json"))
    parser.add_argument("--summary-out", type=Path, default=Path("defectdojo-sync-summary.md"))
    parser.add_argument("--dry-run", action="store_true", help="Validate reports without uploading.")
    parser.add_argument(
        "--strict",
        action="store_true",
        help="Fail with non-zero exit code if any live upload fails or reports are invalid.",
    )
    return parser.parse_args(argv)


def main(argv: list[str] | None = None) -> int:
    args = parse_args(argv)
    today = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%d")
    now_iso = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")

    engagement_name = args.engagement_name.strip() or f"CI-{args.branch}"
    raw_url = os.environ.get("DEFECTDOJO_URL", "").strip()
    api_key = os.environ.get("DEFECTDOJO_API_KEY", "").strip()

    live_mode = (not args.dry_run) and bool(raw_url) and bool(api_key)
    mode_label = "live-upload" if live_mode else "dry-run"

    base_url = ""
    if live_mode:
        try:
            base_url = validate_defectdojo_url(raw_url)
        except ValueError as exc:
            print(f"::error::Invalid DEFECTDOJO_URL configuration: {exc}", file=sys.stderr)
            return 1
    elif not args.dry_run:
        print(
            "Notice: DEFECTDOJO_URL or DEFECTDOJO_API_KEY is not configured; "
            "running in dry-run validation mode."
        )

    reports = discover_reports(args.reports_dir)
    results: list[dict[str, Any]] = []
    failures = 0

    for report in reports:
        entry = dict(report)
        if not report.get("valid", False):
            entry["status"] = "invalid"
            failures += 1
            results.append(entry)
            continue

        fields = build_scan_fields(
            report=report,
            product_name=args.product_name,
            product_type_name=args.product_type,
            engagement_name=engagement_name,
            branch_tag=args.branch,
            commit_hash=args.commit,
            build_id=args.build_id,
            minimum_severity=args.minimum_severity,
            scan_date=today,
        )

        if live_mode:
            upload_res = upload_report(
                base_url=base_url,
                api_key=api_key,
                endpoint_mode=args.endpoint,
                fields=fields,
                file_path=Path(report["file"]),
            )
            entry.update(upload_res)
            if upload_res["status"] != "uploaded":
                failures += 1
        else:
            entry["status"] = "validated (dry-run)"

        results.append(entry)

    manifest = {
        "task": "P25 / TF-51",
        "mode": mode_label,
        "defectdojo_url": base_url if live_mode else "unconfigured/dry-run",
        "product_name": args.product_name,
        "engagement_name": engagement_name,
        "branch_tag": args.branch,
        "commit_hash": args.commit,
        "build_id": args.build_id,
        "timestamp_utc": now_iso,
        "total_reports": len(results),
        "failures": failures,
        "results": results,
    }

    args.manifest_out.parent.mkdir(parents=True, exist_ok=True)
    args.manifest_out.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    write_summary_markdown(manifest, args.summary_out)

    print(f"DefectDojo sync ({mode_label}) processed {len(results)} report(s) with {failures} failure(s).")
    if args.strict and (failures > 0 or len(results) == 0):
        return 1
    if live_mode and failures > 0:
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
