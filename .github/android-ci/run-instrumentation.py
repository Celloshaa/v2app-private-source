"""Run the assembled tests directly, preserving comma-separated runner arguments.

AGP's runner-argument serialization truncates class lists on this pinned toolchain.
Android's documented am instrument protocol supplies exact case outcomes and stacks.
"""
import os
from pathlib import Path
import subprocess
import xml.etree.ElementTree as ET

command = ["adb", "shell", "am", "instrument", "-w", "-r"]
for argument, variable in (("class", "ANDROID_TEST_FILTER"), ("notClass", "ANDROID_TEST_EXCLUDE")):
    value = os.environ.get(variable, "")
    if value:
        command.extend(["-e", argument, value])
command.append("com.v2ray.ang.fdroid.test/androidx.test.runner.AndroidJUnitRunner")
result = subprocess.run(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, timeout=580)
Path(os.environ["RUNNER_TEMP"], "instrumentation-protocol.log").write_text(result.stdout)
suite = ET.Element("testsuite", name="Hosted Android acceptance")
status = {}
field = None
for line in result.stdout.splitlines():
    if line.startswith("INSTRUMENTATION_STATUS: "):
        key, separator, value = line.removeprefix("INSTRUMENTATION_STATUS: ").partition("=")
        if separator:
            status[key] = value
            field = key
    elif line.startswith("INSTRUMENTATION_STATUS_CODE: "):
        code = int(line.rsplit(": ", 1)[1])
        if code != 1 and "class" in status and "test" in status:
            case = ET.SubElement(suite, "testcase", classname=status["class"], name=status["test"])
            if code in (-3, -4):
                ET.SubElement(case, "skipped").text = status.get("stack", status.get("stream", "Skipped"))
            elif code != 0:
                ET.SubElement(case, "failure").text = status.get("stack", status.get("stream", str(code)))
        status = {}
        field = None
    elif line.startswith("INSTRUMENTATION_"):
        field = None
    elif field:
        status[field] += "\n" + line
reports = Path(os.environ["GITHUB_WORKSPACE"]) / "V2rayNG/app/build/outputs/androidTest-results/connected/ci-runner"
reports.mkdir(parents=True, exist_ok=True)
ET.ElementTree(suite).write(reports / "TEST-hosted.xml", encoding="utf-8", xml_declaration=True)
if not list(suite):
    print(result.stdout[-6000:])
assert result.returncode == 0, f"adb instrumentation failed: {result.returncode}"
assert list(suite), "Instrumentation produced no case outcomes"
assert "INSTRUMENTATION_CODE: -1" in result.stdout, "Instrumentation did not finish normally"
assert not any(case.find("failure") is not None or case.find("skipped") is not None for case in suite), "Instrumentation has failed/skipped cases"
