#!/usr/bin/env python3
import json
import os
import tempfile
import unittest
from zap_to_sarif import convert_zap_to_sarif, zap_risk_to_sarif_level

class TestZapToSarif(unittest.TestCase):
    def test_risk_level_mapping(self):
        self.assertEqual(zap_risk_to_sarif_level("3"), "error")
        self.assertEqual(zap_risk_to_sarif_level("2"), "warning")
        self.assertEqual(zap_risk_to_sarif_level("1"), "note")
        self.assertEqual(zap_risk_to_sarif_level("0"), "note")
        self.assertEqual(zap_risk_to_sarif_level("unknown"), "warning")

    def test_empty_directory_produces_valid_sarif(self):
        with tempfile.TemporaryDirectory() as tmpdir:
            out_sarif = os.path.join(tmpdir, "output.sarif")
            count = convert_zap_to_sarif(tmpdir, out_sarif)
            self.assertEqual(count, 0)
            self.assertTrue(os.path.exists(out_sarif))
            with open(out_sarif, "r", encoding="utf-8") as f:
                sarif = json.load(f)
            self.assertEqual(sarif["version"], "2.1.0")
            self.assertEqual(len(sarif["runs"][0]["results"]), 0)

    def test_valid_zap_json_produces_sarif_results(self):
        with tempfile.TemporaryDirectory() as tmpdir:
            mock_zap = {
                "@version": "2.15.0",
                "site": [
                    {
                        "@name": "http://localhost:8080",
                        "alerts": [
                            {
                                "pluginId": "10038",
                                "alertRef": "10038-1",
                                "name": "Content Security Policy (CSP) Header Not Set",
                                "riskcode": "2",
                                "desc": "<p>Content Security Policy (CSP) is an added layer of security.</p>",
                                "solution": "Ensure that your web server transmits a CSP header.",
                                "cweid": "693",
                                "wascid": "15",
                                "instances": [
                                    {
                                        "uri": "http://localhost:8080/health",
                                        "method": "GET"
                                    }
                                ]
                            }
                        ]
                    }
                ]
            }
            json_path = os.path.join(tmpdir, "zap-api-report.json")
            with open(json_path, "w", encoding="utf-8") as f:
                json.dump(mock_zap, f)

            out_sarif = os.path.join(tmpdir, "output.sarif")
            count = convert_zap_to_sarif(tmpdir, out_sarif)
            self.assertEqual(count, 1)

            with open(out_sarif, "r", encoding="utf-8") as f:
                sarif = json.load(f)
            self.assertEqual(sarif["version"], "2.1.0")
            results = sarif["runs"][0]["results"]
            self.assertEqual(len(results), 1)
            self.assertEqual(results[0]["ruleId"], "ZAP-10038")
            self.assertEqual(results[0]["level"], "warning")
            self.assertIn("Content Security Policy", results[0]["message"]["text"])

if __name__ == "__main__":
    unittest.main()
