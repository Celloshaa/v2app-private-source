# Android main-list continuation — source only, 2026-12-07

## Owner's latest instruction

Keep the ordinary v2rayNG interface and behavior. All configurations belong in the main list, organized into Normal and Zapret2 conditions; SlipNet is another configuration family, available through the existing **+ → Add SlipNet** menu. Keep the existing overflow TCP/real-delay test commands and normal start/stop button. Connection Center is optional advanced tooling, not the required connection workflow.

**Stop at source and handoff. Do not start another workflow, assemble an APK, sign, package, or publish a release without a new owner instruction.** The owner will do the remaining verification/build work. This instruction supersedes the earlier automatic full-verification/build/release objective.

## Source checkpoint

- Application source: `4ef9db67b6396f0a1f7d0f99c93038c85c8a831a` on `main`.
- Source metadata: `2.3.15-v2-armv7`, versionCode `756`.
- Earlier related commits: `ca141fdd71cebe13bc208e96319250b044f24436` and compile-import fix `0b1560a06b99a0dc18e0872185db5ce2ca00b90d`.
- This handoff and its pointer in the older handoff are documentation-only additions after the application checkpoint.
- No canonical/release APK was built or published for this source. The existing 2.3.14 release is older code and does not contain these edits.
- `.developer/planner/tasks.json` is the shared plan and remains local WIP; do not stage it or replace unrelated state.

## What changed

### Main list and normal controls

- Each existing profile has its compatible condition rows in the main list: four Normal conditions, two built-in Zapret2 conditions where eligible, and SlipNet Native for SlipNet profiles. Custom eligible Zapret definitions remain available.
- Rows use stable `(profile GUID, strategy ID)` identity. Selection persists the exact strategy and original profile GUID; the ordinary start/stop button uses that selection. Changing the selected condition while running uses the existing restart path.
- Rows are grouped under Normal/Zapret2/SlipNet labels, with the familiar selected stripe and delay text. The profile's existing edit/share/delete controls remain.
- Removed the prominent Connection Center, Add SlipNet, and custom Test All panels from the main page. Removed the custom per-condition test buttons. Existing toolbar menus and start/stop controls remain the normal workflow.
- **+ → Add SlipNet** dispatches `ImportManually(EConfigType.SLIPNET.value)` and opens the existing SlipNet editor/import tools. It is not a VLESS-only pseudo-profile.
- Tests are scoped to the current main-list subscription/filter. The optional Connection Center still exists for advanced tooling.

### Normal test mechanisms

- Main-list TCP tests and Normal real-delay tests use the existing `MSG_MEASURE_CONFIG_START → CoreTestService → RealPingWorkerService` path. Normal HTTP latency uses the existing Xray `CoreNativeManager.measureOutboundDelay` measurement.
- Zapret2 and SlipNet real-delay tests acquire their required isolated runtime through `ConnectionLabManager`, then request that same Xray native latency measurement. The IPC flag `TestServiceMessage.standardLatency` defaults to false, preserving the existing advanced Lab's SOCKS/sniffing probe when not requested by the main list.
- The shared `ConnectionConditionController` queues profile/condition pairs and matches UUID-scoped results. Its normal-worker receiver maps `RealPingResult` back to the requested pair.
- Standard-worker cancellation is scoped to its request ID; legacy blank-ID cancel still cancels all workers. The pure `matchesTestRequest` helper has a new source regression test.
- HTTP latency is displayed/ranked from `egress_delay_ms`, not total setup duration. TCP values can be displayed but cannot become HTTP-verified Connect Best candidates.
- Selected and connected remain distinct. A delay result is not proof that the daemon accepted a live route.
- Selection busy state and test busy state are separated so a brief selection write does not disable/remove every row's keyboard focus. A stable FocusRequester is attached to each condition row. **This follow-up is not runtime-verified.**

### Demonstrated Zapret source defect fixed

Previously, if nfqws2 started and packet-rule installation then failed, the failed-start path only removed rules and could leave its native worker alive. The startup script now has an EXIT/TERM cleanup trap, checks the owned executable/PID, terminates/reaps that worker, removes partial rules, and returns the original failure status. Errors identify the setup stage and include sanitized stderr/native output.

The focused hosted fault-injection case started the real native worker, forced the rule installer to fail with exit 77, and proved the worker and rules were gone. Native-worker ownership also passed. Root authorization is re-probed on a fresh Zapret start so a previous denied probe does not prevent retry after granting access.

## Samsung log: what is established and what is unknown

The owner supplied the last 40 lines of `/data/local/tmp/v2app-zapret2-*/nfqws2.log`:

- Zapret Android `v1.0.6`, source `221d7dff24bfec0cd5ac0a5070b8acef2008af3d`.
- ARMv7 LuaJIT initialized; the native worker ran as UID 1.
- NFQUEUE library opened; IPv4 and IPv6 handlers bound.
- Queue `300` bound and copy-packet mode set.
- Then `TERM received !`, orderly unbind, and library close.

**This log establishes successful native/NFQUEUE startup for that attempt. It does not show the error that made the app stop it, identify who sent TERM, or prove that packet rules, relay, Xray configuration, TLS handshake, or egress succeeded.** Do not diagnose this attempt as a missing executable or inability to open NFQUEUE 300. Do not claim the cleanup fix explains the owner's particular failure. No speculative Samsung/kernel-specific patch was made from this log.

If the owner continues diagnosis, the missing evidence is the surrounding app/RootShell error and test stage, not another native rebuild. A useful read-only collection after reproducing the error is:

```sh
su -c 'logcat -d -t 2000 | grep -E "Zapret2|RootShell|Route candidate|StartCore"'
```

## Verification evidence and limits

Before the owner changed the instruction to source-only:

- Run `47768720117`, job `146459810546`: failed compilation because of a missing `ProfilePresentation` import. Corrected in `0b1560a`.
- Run `47769096892`, job `146461014175`, source `0b1560a`: changed JVM contracts and instrumentation compilation passed. Runtime outcomes:
  - PASS: `MainConditionsUiIntegrationTest#mainTestAllMeasuresEachNormalRowWithoutChangingSelection` using controlled HTTP and invalid-config fixtures.
  - FAIL: `MainConditionsUiIntegrationTest#mainRowsSelectExactVariantsWithTouchKeyboardDpadAndRecreation`, at the keyboard focus assertion, line 58. Touch selection had passed before this assertion; later keyboard/D-pad/recreation assertions were not proven.
  - PASS: both then-current Connection Center UI cases.
  - PASS: `RootedParityIntegrationTest#zapretStartupFailureStopsItsWorkerAndReportsStage`.
  - PASS: `RootedParityIntegrationTest#customProfilesPersistAndNativeWorkersRespectOwnership`.

**Source `4ef9db6` was edited after that run. It has only source/diff sanitation evidence. No new test, compiler, emulator, APK build, signing, or release was run after the owner's stop instruction.** Do not present the earlier passing cases as proof of the subsequent standard-worker IPC, scoped cancellation, toolbar/menu, focus, or SlipNet-plus-menu changes.

Not run on the final source: compilation; updated JVM tests; normal-worker result/cancel IPC; focused UI acceptance (including keyboard/D-pad/recreation); new plus-menu SlipNet case; actual Samsung A13 Android 14/Magisk behavior; spoken TalkBack; full verification; release assembly/package checks.

The owner-provided nine VLESS links were exercised in older focused run `47690592451` across Normal/Zapret conditions, but the per-endpoint report was not exported before unrelated test failures stopped that job. Do not claim all links connected. They were not retested in the current focused runs. The exact private Windows SlipNet URI remains unavailable; the repository contains its runtime and implementation, not a located usable owner URI.

## Owner-controlled continuation

Only if the owner elects to continue testing: first inspect the final source, then use one smallest hosted gate for the updated JVM contracts and main-list/advanced UI, request-cancellation, and failed-start ownership cases. The new/updated acceptance sources are `MainConditionsUiIntegrationTest`, `ConnectionCenterUiIntegrationTest`, `ConnectionCenterContractTest`, `TestRequestOwnershipTest`, and the focused RootedParity cases above. Record actual phone findings separately from hosted fixture results.

Keep Gradle, native, dependency, signing, and emulator caches. Reuse unchanged native/package evidence, including run `46866701321` and the older green 2.3.14 boundaries. Do not dispatch duplicate runs or rerun owner endpoints merely to obtain a green job.

If a new APK is later authorized, freeze a stable source SHA, run one final full hosted verification, and build one canonical APK consuming that evidence. Promote the same bytes. `.github/workflows/android-promote.yml` still points to the **old 2.3.14 artifact** and must not be used as if it publishes this source. Its existing application-source compare guard should reject inappropriate promotion.
