"""Print every instrumentation outcome without an unbounded Compose tree dump."""
import os
from pathlib import Path
import xml.etree.ElementTree as ET

reports = Path(os.environ["GITHUB_WORKSPACE"]) / "V2rayNG/app/build/outputs/androidTest-results/connected/ci-runner"
outcomes = {}
for path in sorted(reports.rglob("*.xml")):
    try:
        root = ET.parse(path).getroot()
    except ET.ParseError:
        continue
    for case in root.iter("testcase"):
        failures = case.findall("failure") + case.findall("error")
        state = "FAIL" if failures else "SKIP" if case.find("skipped") is not None else "PASS"
        outcomes[(case.get('classname'), case.get('name'))] = state
        print(f"{state}: {case.get('classname')}#{case.get('name')}")
        for failure in failures:
            print((failure.text or failure.get("message", ""))[:2500])
assert outcomes, "Instrumentation executed no test cases"
assert all(state == "PASS" for state in outcomes.values()), "Instrumentation has failed or skipped cases"
if os.environ.get("REQUIRE_FULL_RUNTIME") == "true":
    package = "com.v2ray.ang.bypass."
    required = {
        (package + "RootedParityIntegrationTest", name) for name in (
            "rootedLifecycleRollbackAndCleanup", "sharedProxyAndVpnSwitchStopContracts",
            "customProfilesPersistAndNativeWorkersRespectOwnership", "slipnetRealReadinessTasksAndWorkerDeath",
            "domainCandidateAcceptanceApplyAndStaleResultRejection", "zapretStartupFailureStopsItsWorkerAndReportsStage")
    } | {
        (package + "ConnectionLabUiIntegrationTest", name) for name in (
            "customFormPersistsReopensAndSupportsKeyboardActivationWithIme", "invalidInputAndSlipnetMaskingSurviveRecreation")
    } | {
        (package + "ConnectionCenterUiIntegrationTest", name) for name in (
            "advancedCenterShowsWindowsConditionsAndSlipnetImport", "matrixSurvivesRecreationAndKeyboardCanOpenSlipnetWithoutLeakingUri")
    }
    required |= {(package + "MainConditionsUiIntegrationTest", name) for name in (
        "mainRowsSelectExactVariantsWithTouchKeyboardDpadAndRecreation", "mainTestAllMeasuresEachNormalRowWithoutChangingSelection", "plusMenuOffersSlipnetAsANormalProfileFamily")}
    assert all(outcomes.get(test) == "PASS" for test in required), {
        test: outcomes.get(test, "MISSING") for test in required if outcomes.get(test) != "PASS"
    }
