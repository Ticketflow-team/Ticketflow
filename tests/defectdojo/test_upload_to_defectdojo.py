#!/usr/bin/env python3
"""Unit tests for TicketFlow Guardian P25 DefectDojo ingestion tool."""

from __future__ import annotations

import json
import os
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

SCRIPTS_DIR = Path(__file__).resolve().parents[2] / "scripts" / "defectdojo"
sys.path.insert(0, str(SCRIPTS_DIR))

import upload_to_defectdojo as dd  # noqa: E402


class TestDefectDojoUrlValidation(unittest.TestCase):
    def test_accepts_https_remote_and_strips_trailing_slash(self) -> None:
        self.assertEqual(
            dd.validate_defectdojo_url("https://defectdojo.ticketflow.internal/"),
            "https://defectdojo.ticketflow.internal",
        )

    def test_accepts_http_for_loopback_hosts_only(self) -> None:
        self.assertEqual(dd.validate_defectdojo_url("http://localhost:8081/"), "http://localhost:8081")
        self.assertEqual(dd.validate_defectdojo_url("http://127.0.0.1:8081"), "http://127.0.0.1:8081")

    def test_rejects_http_for_non_local_host(self) -> None:
        with self.assertRaises(ValueError):
            dd.validate_defectdojo_url("http://defectdojo.example.com:8081")

    def test_rejects_unsupported_scheme_and_embedded_credentials(self) -> None:
        with self.assertRaises(ValueError):
            dd.validate_defectdojo_url("file:///etc/passwd")
        with self.assertRaises(ValueError):
            dd.validate_defectdojo_url("https://user:secret@defectdojo.example.com")
        with self.assertRaises(ValueError):
            dd.validate_defectdojo_url("   ")


class TestSecretRedactionAndMultipart(unittest.TestCase):
    def test_redact_secret_masks_api_key(self) -> None:
        msg = "Authorization failed for token super-secret-dd-key-123"
        self.assertEqual(
            dd.redact_secret(msg, "super-secret-dd-key-123"),
            "Authorization failed for token ***REDACTED***",
        )

    def test_build_multipart_body_contains_fields_and_file(self) -> None:
        with tempfile.TemporaryDirectory() as tmpdir:
            sample = Path(tmpdir) / "semgrep.sarif"
            sample.write_text('{"version": "2.1.0", "runs": []}', encoding="utf-8")
            body, ctype = dd.build_multipart_body(
                {"scan_type": "SARIF", "product_name": "TicketFlow Guardian"},
                "file",
                sample,
            )
            self.assertTrue(ctype.startswith("multipart/form-data; boundary=----TicketFlowBoundary"))
            self.assertIn(b'name="scan_type"', body)
            self.assertIn(b"SARIF", body)
            self.assertIn(b'filename="semgrep.sarif"', body)
            self.assertIn(b'"version": "2.1.0"', body)


class TestDiscoveryAndCliFlow(unittest.TestCase):
    def _create_sample_reports(self, root: Path) -> None:
        (root / "sast").mkdir(parents=True)
        (root / "sast" / "semgrep.sarif").write_text(
            json.dumps({"version": "2.1.0", "runs": [{"results": [{"ruleId": "r1"}]}]}),
            encoding="utf-8",
        )
        (root / "sca").mkdir(parents=True)
        (root / "sca" / "osv-report.sarif").write_text(
            json.dumps({"version": "2.1.0", "runs": [{"results": []}]}),
            encoding="utf-8",
        )
        (root / "image").mkdir(parents=True)
        (root / "image" / "trivy-image.json").write_text(
            json.dumps({"Results": [{"Vulnerabilities": [{"VulnerabilityID": "CVE-2026-0001"}]}]}),
            encoding="utf-8",
        )
        (root / "image" / "trivy-image.sarif").write_text(
            json.dumps({"version": "2.1.0", "runs": []}),
            encoding="utf-8",
        )
        (root / "iac").mkdir(parents=True)
        (root / "iac" / "checkov.json").write_text(
            json.dumps({"results": {"failed_checks": [{"check_id": "CKV_1"}, {"check_id": "CKV_2"}]}}),
            encoding="utf-8",
        )
        (root / "dast").mkdir(parents=True)
        (root / "dast" / "zap-report.sarif").write_text(
            json.dumps({"version": "2.1.0", "runs": [{"results": []}]}),
            encoding="utf-8",
        )

    def test_discover_reports_prefers_primary_and_counts_findings(self) -> None:
        with tempfile.TemporaryDirectory() as tmpdir:
            root = Path(tmpdir)
            self._create_sample_reports(root)
            reports = dd.discover_reports(root)
            self.assertEqual(len(reports), 5)
            by_stage = {r["stage"]: r for r in reports}
            self.assertEqual(by_stage["SAST"]["findings_hint"], 1)
            self.assertEqual(by_stage["Container"]["scan_type"], "Trivy Scan")
            self.assertEqual(by_stage["Container"]["findings_hint"], 1)
            self.assertEqual(by_stage["IaC"]["scan_type"], "Checkov Scan")
            self.assertEqual(by_stage["IaC"]["findings_hint"], 2)

    def test_main_dry_run_generates_manifest_and_summary(self) -> None:
        with tempfile.TemporaryDirectory() as tmpdir:
            root = Path(tmpdir)
            reports_dir = root / "reports"
            self._create_sample_reports(reports_dir)
            manifest_path = root / "out" / "manifest.json"
            summary_path = root / "out" / "summary.md"

            rc = dd.main(
                [
                    "--reports-dir",
                    str(reports_dir),
                    "--branch",
                    "main",
                    "--commit",
                    "abcdef1234567890",
                    "--manifest-out",
                    str(manifest_path),
                    "--summary-out",
                    str(summary_path),
                    "--dry-run",
                    "--strict",
                ]
            )
            self.assertEqual(rc, 0)
            manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
            self.assertEqual(manifest["mode"], "dry-run")
            self.assertEqual(manifest["total_reports"], 5)
            self.assertEqual(manifest["failures"], 0)
            self.assertIn("DefectDojo Ingestion Report", summary_path.read_text(encoding="utf-8"))

    def test_main_strict_fails_on_invalid_json_report(self) -> None:
        with tempfile.TemporaryDirectory() as tmpdir:
            root = Path(tmpdir)
            reports_dir = root / "reports"
            reports_dir.mkdir()
            (reports_dir / "semgrep.sarif").write_text("{not-valid-json", encoding="utf-8")

            rc = dd.main(
                [
                    "--reports-dir",
                    str(reports_dir),
                    "--manifest-out",
                    str(root / "manifest.json"),
                    "--summary-out",
                    str(root / "summary.md"),
                    "--dry-run",
                    "--strict",
                ]
            )
            self.assertEqual(rc, 1)

    def test_live_upload_sends_token_header_and_never_leaks_secret(self) -> None:
        with tempfile.TemporaryDirectory() as tmpdir:
            root = Path(tmpdir)
            reports_dir = root / "reports"
            reports_dir.mkdir()
            (reports_dir / "semgrep.sarif").write_text(
                json.dumps({"version": "2.1.0", "runs": [{"results": []}]}),
                encoding="utf-8",
            )
            manifest_path = root / "manifest.json"
            summary_path = root / "summary.md"

            fake_resp = mock.MagicMock()
            fake_resp.status = 201
            fake_resp.read.return_value = b'{"test": 42, "engagement_id": 7, "product_id": 1}'
            fake_resp.__enter__.return_value = fake_resp

            captured_requests = []

            def fake_urlopen(req, timeout=30):
                captured_requests.append(req)
                return fake_resp

            secret_token = "dd_test_token_do_not_leak"
            with mock.patch.dict(
                os.environ,
                {"DEFECTDOJO_URL": "https://dojo.ticketflow.test", "DEFECTDOJO_API_KEY": secret_token},
                clear=False,
            ), mock.patch("urllib.request.urlopen", side_effect=fake_urlopen):
                rc = dd.main(
                    [
                        "--reports-dir",
                        str(reports_dir),
                        "--manifest-out",
                        str(manifest_path),
                        "--summary-out",
                        str(summary_path),
                        "--strict",
                    ]
                )

            self.assertEqual(rc, 0)
            self.assertEqual(len(captured_requests), 1)
            self.assertEqual(
                captured_requests[0].full_url,
                "https://dojo.ticketflow.test/api/v2/reimport-scan/",
            )
            self.assertEqual(captured_requests[0].headers.get("Authorization"), f"Token {secret_token}")
            manifest_text = manifest_path.read_text(encoding="utf-8")
            self.assertNotIn(secret_token, manifest_text)
            self.assertNotIn(secret_token, summary_path.read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
