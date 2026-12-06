"""Print every instrumentation outcome without an unbounded Compose tree dump."""
import os
from pathlib import Path
import xml.etree.ElementTree as ET

reports = Path(os.environ["GITHUB_WORKSPACE"]) / "V2rayNG/app/build/outputs/androidTest-results/connected"
for path in sorted(reports.rglob("*.xml")):
    try:
        root = ET.parse(path).getroot()
    except ET.ParseError:
        continue
    for case in root.iter("testcase"):
        failures = case.findall("failure") + case.findall("error")
        state = "FAIL" if failures else "SKIP" if case.find("skipped") is not None else "PASS"
        print(f"{state}: {case.get('classname')}#{case.get('name')}")
        for failure in failures:
            print((failure.text or failure.get("message", ""))[:2500])
