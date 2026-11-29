#!/usr/bin/env python3
"""
Convert OWASP ZAP JSON reports into standard SARIF 2.1.0 format
for integration with GitHub Security tab and DefectDojo.
Part of TicketFlow Guardian - Bloc D / P19 (TF-48 / TF-40).
"""

import json
import os
import sys
import glob

def zap_risk_to_sarif_level(riskcode):
    # ZAP risk codes: 0: Informational, 1: Low, 2: Medium, 3: High
    mapping = {
        "0": "note",
        "1": "note",
        "2": "warning",
        "3": "error"
    }
    return mapping.get(str(riskcode), "warning")

def convert_zap_to_sarif(report_dir, output_sarif_path):
    json_files = glob.glob(os.path.join(report_dir, "*zap*.json"))

    rules = {}
    results = []

    for fpath in json_files:
        try:
            with open(fpath, "r", encoding="utf-8") as f:
                data = json.load(f)
        except Exception as e:
            print(f"Warning: could not read {fpath}: {e}", file=sys.stderr)
            continue

        sites = data.get("site", [])
        if isinstance(sites, dict):
            sites = [sites]

        for site in sites:
            alerts = site.get("alerts", [])
            for alert in alerts:
                plugin_id = str(alert.get("pluginId", alert.get("alertRef", "ZAP-RULE")))
                rule_id = f"ZAP-{plugin_id}"
                rule_name = alert.get("name", alert.get("alert", "ZAP Alert"))
                risk_code = str(alert.get("riskcode", "1"))
                level = zap_risk_to_sarif_level(risk_code)
                desc = alert.get("desc", rule_name)
                solution = alert.get("solution", "")
                cweid = alert.get("cweid", "")
                wascid = alert.get("wascid", "")

                if rule_id not in rules:
                    rule_def = {
                        "id": rule_id,
                        "name": rule_name,
                        "shortDescription": {"text": rule_name},
                        "fullDescription": {"text": desc.replace("<p>", "").replace("</p>", "\n")},
                        "defaultConfiguration": {"level": level},
                        "help": {
                            "text": f"Solution: {solution}\nCWE: {cweid}\nWASC: {wascid}",
                            "markdown": f"### Remediation\n\n{solution}\n\n- **CWE:** {cweid}\n- **WASC:** {wascid}"
                        },
                        "properties": {
                            "precision": "high",
                            "security-severity": "8.0" if level == "error" else ("5.0" if level == "warning" else "2.0")
                        }
                    }
                    rules[rule_id] = rule_def

                instances = alert.get("instances", [])
                if not instances:
                    instances = [{"uri": site.get("@name", "http://localhost:8080"), "method": "GET"}]

                for inst in instances:
                    uri = inst.get("uri", site.get("@name", "http://localhost:8080"))
                    method = inst.get("method", "GET")
                    param = inst.get("param", "")
                    evidence = inst.get("evidence", "")

                    msg_text = f"[{rule_name}] at {method} {uri}"
                    if param:
                        msg_text += f" (parameter: {param})"
                    if evidence:
                        msg_text += f" Evidence: {evidence}"

                    result_entry = {
                        "ruleId": rule_id,
                        "level": level,
                        "message": {"text": msg_text},
                        "locations": [
                            {
                                "physicalLocation": {
                                    "artifactLocation": {
                                        "uri": uri
                                    },
                                    "region": {
                                        "startLine": 1,
                                        "startColumn": 1
                                    }
                                }
                            }
                        ]
                    }
                    results.append(result_entry)

    sarif = {
        "$schema": "https://raw.githubusercontent.com/oasis-tcs/sarif-spec/master/Schemata/sarif-schema-2.1.0.json",
        "version": "2.1.0",
        "runs": [
            {
                "tool": {
                    "driver": {
                        "name": "OWASP ZAP",
                        "informationUri": "https://www.zaproxy.org/",
                        "version": "2.15.0",
                        "rules": list(rules.values())
                    }
                },
                "results": results
            }
        ]
    }

    os.makedirs(os.path.dirname(os.path.abspath(output_sarif_path)), exist_ok=True)
    with open(output_sarif_path, "w", encoding="utf-8") as f:
        json.dump(sarif, f, indent=2)

    print(f"Successfully generated SARIF report with {len(results)} finding(s) at {output_sarif_path}")
    return len(results)

if __name__ == "__main__":
    report_dir = sys.argv[1] if len(sys.argv) > 1 else "dast-reports"
    out_sarif = sys.argv[2] if len(sys.argv) > 2 else os.path.join(report_dir, "zap-report.sarif")
    convert_zap_to_sarif(report_dir, out_sarif)
