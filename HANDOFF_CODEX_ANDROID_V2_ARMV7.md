> **Latest owner override — 2026-12-07:** source changes and handoff only; no further workflow/build/APK/release dispatch. Read [HANDOFF_ANDROID_MAINLIST_SOURCE_ONLY.md](HANDOFF_ANDROID_MAINLIST_SOURCE_ONLY.md) for the current main-list UI contract, exact source checkpoint, passing/failing evidence, and Samsung log limits. Earlier automatic build/release instructions below are superseded by this owner instruction.

# CODEX HANDOFF - Finish V2App Android ARMv7 APK

## 1. Owner objective

Finish the Android APK as fast as possible with the same observable behavior and feature set as the latest corrected Windows V2App v2, adapted correctly to rooted Android rather than mechanically porting Windows APIs.

Primary delivery target now:
- rooted Android with Magisk/root available;
- armeabi-v7a / ARMv7 32-bit APK only for the owner's stated A13 target;
- arm64 or other device variants are out of scope unless requested later;
- SlipNet, Zapret2, Connection Lab/Smart Test, route truth, root networking, cleanup, recovery, masking and all corrected v2 behavior must work together.

The owner wants the experience to feel like the latest corrected Windows v2 running on Android. If a Windows-v2 implementation bug is discovered but the corrected intended contract is clear, fix the Android behavior and add a regression test; do not blindly reproduce a known bug.

Do not depend on Developer tooling. Codex opens and works in this repository directly.

## 2. Non-negotiable execution rule

Every executable repository operation must run in GitHub Actions.

Do not run Gradle, compiler/linker, native build, unit/integration tests, emulator, APK build/package, signing or release locally/on the Codex host/server.

Local work is limited to:
- reading/searching source;
- editing source/docs/workflows;
- Git/source-state inspection and commits;
- non-executable text/static sanitation.

Use GitHub Actions for all compile/build/test/native/emulator/package/release evidence. Preserve useful caches. Do not spend server resources on project execution.

### 2.1 Mandatory agile / CI-efficiency cadence

Optimize for fast delivery and minimum sufficient evidence. Oververification is a defect.

Use this iteration loop:
inspect -> implement a coherent bounded batch -> cheap source/diff sanitation -> one smallest invalidated GitHub gate -> fix only demonstrated failures -> rerun only that failed/invalidated scope.

Mandatory rules:
- Do not build or test after every file edit, commit, subtask or small change.
- Group related changes that invalidate the same verification boundary, then run that gate once for the batch.
- Before dispatching CI, state which trust boundary the change invalidated. If an existing green run still proves an unaffected boundary, reuse it.
- Reuse run 46866701321 evidence for unchanged SlipNet/Zapret/cross-process/package behavior. Do not reconfirm it merely because development resumed.
- During Phase 2 iteration, prefer focused contract/unit checks. Do not run assembleFdroidRelease unless the change can affect compilation, resources, manifest, native/package contents, Gradle/workflow packaging, or a final candidate boundary.
- Do not run the rooted emulator matrix for every Phase 2 edit. Run it when behavior crossing Android process/root/network/runtime boundaries is ready enough to test, and again only if a later change invalidates that evidence.
- Do not run universal/arm64 delivery builds. Build non-ARMv7 ABIs only when a hosted emulator or a distinct CI proof genuinely requires them.
- If a hosted gate fails, inspect its exact job/log evidence, patch the demonstrated cause, and rerun only the failed gate or directly dependent scope. Never restart the whole pipeline by default.
- Never dispatch a duplicate workflow while an equivalent run for the same SHA/scope is already running or already green.
- Preserve Gradle/native/dependency/emulator caches. Never clean caches or intermediates speculatively.
- Do not repeatedly re-audit Windows authority or already-mapped source unless the current implementation exposes an ambiguity that affects a decision.
- Do not add extra tests that prove the same property at the same trust boundary. Every retained gate must prove a distinct necessary property.
- Once all Phase 2 source is stable, freeze the SHA and run exactly one full hosted verification matrix for that candidate.
- After that exact-SHA full matrix is green, build the canonical armeabi-v7a APK exactly once. The build consumes the verification evidence; it must not rerun the full verification suite.
- Reuse the same accepted APK bytes for artifact retention/release/provenance. Do not rebuild, repackage or reverify unchanged bytes.
- If a source change occurs after the canonical build, invalidate only the evidence/artifact actually affected and repeat the minimum necessary downstream path.

The objective is not maximum test count. The objective is the fastest path to a trustworthy final ARMv7 APK with no redundant CI, builds, polling, audits or artifact churn.

## 3. Windows v2 behavioral authority

When behavior differs, use this order:

1. origin/fix/w6r-canonical-refreeze-2026-10-28 tip 8187ad0
2. frozen Windows snapshot c051f48118b4694f264e6eb9a6a43c9eba5d1af1 / tag windows-v1-final-2026-10-28
3. R4 recovery 5f190c9 / tag windows-r4-recovery-2026-10-27
4. upstream 2dust/v2rayN 7.25.6 at 1883178b5f1e222b6c6db2782e7a3d989b7cc18f

The five post-final corrections are part of v2 authority:
- d062bf1 - canonical SOCKS 10809/isolation
- b28b3be - corrected runtime/acceptance paths
- 555638e - durable SlipNet lifecycle logging
- d68aac6 - truthful live-route/SlipNet UI
- 8187ad0 - unified truthful display/masking

Primary reference documents:
- docs/windows-android-parity-authority.md
- docs/android-source-provenance.md
- shrimp-rules.md

Do not revive the superseded old BypassAutoTestManager design. The corrected Connection Lab path is the acceptance/testing authority.

## 4. Current repository state

Branch: main
Current clean HEAD: 4dfb20847b8cf8b25b28d4a4ce717b60aad21caa

Android host baseline:
- upstream 2dust/v2rayNG
- version 2.3.13
- exact commit 01b4630fdd8ba8cebd8aad74683584823942871c

Pinned native dependencies:
- AndroidLibXrayLite 76a6e2172210613fcb4aa32b6de55bcd9452ce43
- hev-socks5-tunnel 107a5083cb33d729a476c8282745dfc2f12e48e2
- SlipNet CLI baseline 94b255f3bb376f4008988e582846d81f160d4ada
- SlipNet release family v2.5.5
- Zapret2 Android payload currently built from v1.0.6 / hash 221d7dff24bfec0cd5ac0a5070b8acef2008af3d
- NDK 30.0.16248370

Historical A6 evidence confirms the earlier Android target was ARMv7 and used one V2App/v2rayNG service architecture, native SlipNet CLI, opaque SlipNet URI storage and SlipNet -> SOCKS ready -> Xray startup order. The old source was not recovered; current Android is an evidence-based reconstruction.

## 5. What is already implemented and hosted-verified

### SlipNet
Implemented in the existing Android architecture:
- slipnet:// and slipnet-enc://
- raw URI stored opaquely
- canonical safe display/masking
- fixed local SlipNet bridge on 127.0.0.1:10880
- canonical V2App SOCKS fallback 10809
- native packaged SlipNet CLI/core, not the upstream SlipNet Android app
- lifecycle: SlipNet start -> real SOCKS readiness -> Xray/core -> active
- reverse cleanup
- runtime-exit invalidation
- bounded GUI scanner
- durable lifecycle logging

### Root/Magisk path
Implemented:
- user-facing Root mode
- root request through su -c id -u
- dedicated CoreRootService
- root transparent routing through existing root/TUN/iptables path
- HEV/tun2socks ownership/cleanup
- no fake Android root permission in the manifest; Magisk/su is the authority

### Zapret2 / strategy parity batch
Commit 10bdd79f9f8b19f52e64cd3b4e8f9e576b8015e3 added:
- explicit node + strategy identity
- separate last Smart Test state vs live route state
- built-in Zapret2 profiles and strict validation before privileged/native execution
- rooted Android NFQUEUE/nfqws2 lifecycle owner
- per-flow test relay/source-port isolation
- SOCKS readiness + egress acceptance before publishing live state
- minimal Connection Lab UI
- ARMv7/arm64/x86_64 native Zapret2 payload build and package checks

Hosted run 46861303648 is fully green for that batch.

### Cross-process/truthful-route batch
Commit 4dfb20847b8cf8b25b28d4a4ce717b60aad21caa added:
- accepted live route and last-test state in existing MMKV multi-process authority
- persisted Zapret owner PID/executable liveness across processes
- Connection Lab in existing CoreTestService :tasks process with request-scoped IPC/cancellation
- process-independent SlipNet bridge readiness
- truthful main UI separation of selected profile, service-running and exact accepted live node+strategy

Hosted run 46866701321 on this exact SHA is fully green:
- focused Windows-v2 parity tests: PASS
- assembleFdroidRelease: PASS
- ARMv7 and universal native payload packaging assertions: PASS

There are no newer Android targeted workflow runs as of 2026-12-06.

Run 46865979522 on the same SHA was externally cancelled during APK assembly after tests had already passed; it is not a source failure and is superseded by green run 46866701321.

Current Android targeted runs #1-#8 have zero uploaded Actions artifacts; current workflow deliberately keeps intermediates out of artifact storage.

Important current files:
- V2rayNG/app/src/main/java/com/v2ray/ang/bypass/ConnectionLabManager.kt
- V2rayNG/app/src/main/java/com/v2ray/ang/bypass/ConnectionRouteState.kt
- V2rayNG/app/src/main/java/com/v2ray/ang/bypass/ConnectionStrategyManager.kt
- V2rayNG/app/src/main/java/com/v2ray/ang/bypass/Zapret2ProfileManager.kt
- V2rayNG/app/src/main/java/com/v2ray/ang/root/Zapret2RuntimeManager.kt
- V2rayNG/app/src/main/java/com/v2ray/ang/core/CoreServiceManager.kt
- V2rayNG/app/src/main/java/com/v2ray/ang/core/SlipNetRuntimeManager.kt
- V2rayNG/app/src/main/java/com/v2ray/ang/service/CoreTestService.kt
- V2rayNG/app/src/main/java/com/v2ray/ang/ui/bypass/ConnectionLabActivity.kt
- V2rayNG/app/src/test/java/com/v2ray/ang/bypass/ConnectionParityContractTest.kt
- .github/workflows/android-verify.yml

## 6. Phase 2 is NOT complete - exact remaining work

Do not redo already-green SlipNet/Zapret/cross-process work unless a new change invalidates it.

### A. Domain Candidate / Domain Resolver parity
Current Android source has no DomainCandidate/DomainResolver implementation.

Implement the observable Windows-v2 behavior using Android-native UI/state:
- candidate catalog/resolution
- supported profile hostname fields
- selected-profile integration
- status/result tracking
- canonical profile display/masking
- no raw sensitive URI leakage

Windows reference starts at section 2.2 of docs/windows-android-parity-authority.md and the corresponding Windows source.

### B. Generic Private Default functional-identity policy
Current Android source has no generic equivalent of the corrected Windows Private Default runtime policy.

Implement runtime/default recognition using functional/canonical profile identity, not remarks/display labels. Keep presentation separate from runtime authority.

### C. Transactional failed-candidate restoration
Current CoreServiceManager already does the correct:
start candidate -> SOCKS ready -> egress validation -> mark live

But when startup/acceptance fails it clears/stops the candidate and does not restore a previously accepted route.

Implement the corrected v2 contract:
- preserve the previous accepted node + strategy + required runtime identity;
- switch/connect transactionally;
- only publish the new route after readiness + egress acceptance;
- on timeout/failure/cancellation stop all candidate-owned resources and restore the previous route/state;
- never overwrite newer external/user-owned network state;
- preserve a running route during Smart Test whenever isolation is possible;
- if a test cannot be isolated, report an isolation limitation instead of silently changing the live route.

### D. Custom Zapret profile support
Current Android strategy code is built-in-only:
- getBuiltInProfiles()
- isBuiltIn(...)
- find(...) searches built-ins only

Implement the applicable Windows-v2 custom profile behavior:
- persisted custom definitions
- strict profile/Lua/desync validation before root/native execution
- selectable custom strategy identity
- Connection Lab support
- live-route identity
- safe edit/display/persistence
- cleanup and recovery identical to built-in strategy ownership

Do not add arbitrary native argument passthrough. Validation remains authoritative.

## 7. Shrimp plan migration for Codex

Codex must not use Developer. Recreate/register this plan in Codex's own Shrimp/task system and continue from the real current state.

Original plan revision: 941ed623fd42e8888f053638105d09578566afe7a9df59601c819fac68394a7b

Tasks to mirror:

1. 90e99029-e288-454b-b0d3-8a323d7b4981
   - Phase 1 - Freeze Windows authority and Android parity contract
   - state: completed

2. 30de6745-2cb6-4eeb-bd52-952df54b118b
   - Phase 2 - Establish Android source and implement Windows behavioral parity
   - state: in progress
   - only the four items in section 6 remain, followed by targeted hosted verification

3. e1906f3e-9369-4593-8e7f-3c360ae15d29
   - Phase 3 - Prove hosted Android acceptance and produce canonical APK
   - state: pending
   - depends on Phase 2

Codex should keep this dependency order, but once Phase 2 is green it should proceed directly through Phase 3 without waiting for another owner prompt.

## 8. Phase 3 - finish and deliver the APK

After Phase 2 is fully green:

### Hosted rooted Android acceptance
Add/finalize GitHub Actions integration using a maintained non-Play, debuggable/root-capable Android emulator.

Explicitly prove root at runtime, e.g. su -c id -u returns 0; do not assume root from image name.

Exercise at minimum:
- install/start/restart/upgrade path
- Root mode startup and teardown
- su-equivalent privileged command path in CI
- SlipNet import/edit/masking/scanning/start/readiness/exit
- Direct and Zapret strategies, including custom Zapret profiles
- Connection Lab result/stage/state
- selected vs last-tested vs connected separation
- exact node+strategy live route
- process/native worker death invalidation
- SOCKS readiness + real egress acceptance
- failed candidate rollback to previous accepted route
- cancellation/failure cleanup
- root routing/NFQUEUE/TUN cleanup
- crash/process-death durable ownership recovery
- network handover/reload
- durable diagnostic logs
- canonical profile display/masking

### ARMv7 boundary
Primary final target is armeabi-v7a only.

Keep x86_64/arm64 native builds only where they are useful to hosted emulator/tooling; they are not current delivery artifacts.

For ARMv7:
- build SlipNet and Zapret2 native payloads for armeabi-v7a
- inspect ELF architecture/loader/dependencies
- verify expected native files and Zapret Lua assets in the ARMv7 APK
- exercise 32-bit ARM native components through a meaningful hosted ARM/QEMU/translation boundary where feasible
- never claim x86_64 emulator success alone proves ARMv7

### Exact-SHA finalization
When all source is stable:
1. freeze exact source SHA;
2. run one full hosted verification matrix on that exact SHA;
3. if green, build the canonical APK once from that verified SHA;
4. retain the existing armeabi-v7a split APK as the owner delivery artifact;
5. record artifact ID/name, SHA-256 digest, source SHA, workflow run/job IDs;
6. do not rebuild unchanged source;
7. set intermediate uploaded artifacts to retention-days: 1 and delete consumed intermediates where safe;
8. preserve useful caches;
9. retain only the final canonical ARMv7 APK and required provenance/evidence.

## 9. Definition of done

Do not report completion until all are true:
- the four remaining Phase 2 parity gaps are implemented;
- all changed contracts have hosted GitHub tests;
- Phase 2 targeted hosted verification is green;
- rooted emulator integration is green and root is explicitly proven;
- ARMv7 native/package checks are green;
- SlipNet and Zapret2 behavior matches the latest corrected Windows v2 contracts;
- failure/cancellation/process-death cleanup and previous-route restoration are proven;
- selected/tested/live state and display/masking are truthful;
- exact-SHA full hosted matrix is green;
- one canonical armeabi-v7a APK is built and retained;
- artifact identity + SHA-256 + source SHA are recorded;
- no local/server project build/test/emulator work was used.

Hosted CI cannot prove every owner-network, kernel or vendor quirk. Do not fake that proof. The goal is behavioral equivalence: if corrected Windows v2 succeeds on the owner's network, Android should follow the same strategy/SlipNet/Zapret acceptance semantics, subject only to Android/kernel-specific residuals that must be reported explicitly.

## 10. Do not waste time on these

- Do not re-audit or rewrite already-green SlipNet/Zapret/cross-process code without a demonstrated reason.
- Do not change pinned dependencies casually.
- Do not create a second VPN/root/network monitoring/test architecture.
- Do not copy Windows APIs; preserve behavior/state-machine/safety contracts.
- Do not run local Gradle/native/test/emulator commands.
- Do not retain universal/arm64 APK as the current owner deliverable.
- Do not call a route connected because the core exists or because an old Smart Test passed.
- Do not trust-all TLS, bypass hostname verification, or accept arbitrary unvalidated desync/native arguments.
- Do not rebuild the final APK after exact-SHA acceptance.

Immediate next action: inspect the Windows reference for the four remaining Phase 2 gaps, implement them against the existing Android architecture, add the narrow hosted tests, dispatch the smallest invalidated GitHub Actions gate, fix only demonstrated failures, complete Phase 2, then execute Phase 3 through canonical ARMv7 APK delivery.
