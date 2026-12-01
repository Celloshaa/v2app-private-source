# Development Guidelines

## Authority and scope

- Treat this repository as the Windows V2App source archive and the evidence base for Android parity work.
- Use this behavioral authority order for all parity decisions:
  1. `origin/fix/w6r-canonical-refreeze-2026-10-28` at `8187ad0` for the latest proven Windows behavior.
  2. Frozen Windows v1 snapshot `c051f48` / tag `windows-v1-final-2026-10-28`.
  3. R4 recovery snapshot `5f190c9` / tag `windows-r4-recovery-2026-10-27`.
  4. Original upstream `2dust/v2rayN` tag `7.25.6` at `1883178b5f1e222b6c6db2782e7a3d989b7cc18f`.
- Never treat a later documentation-only `main` HEAD as proof of later Windows runtime behavior. Resolve Windows behavior against the refs above.
- Keep Shrimp as the only task/progress authority. Use parity documents for evidence, contracts, decisions, and findings only; do not duplicate task status in documents.
- Do not invent an Android source tree. No Android/Gradle/Kotlin/Java project is currently present in this repository or identified in the accessible GitHub account.

## Repository areas that must be considered together

- Treat the following as one coordinated bypass/runtime subsystem:
  - `v2rayN/ServiceLib/Manager/ConnectionLabManager.cs`
  - `v2rayN/ServiceLib/Manager/BypassProfileManager.cs`
  - `v2rayN/ServiceLib/Manager/DomainCandidateResolverManager.cs`
  - `v2rayN/ServiceLib/Manager/SlipNetManager.cs`
  - `v2rayN/ServiceLib/Manager/Zapret2Manager.cs`
  - `v2rayN/ServiceLib/Manager/Zapret2FlowRelay.cs`
  - `v2rayN/ServiceLib/Manager/Zapret2OptimizationCatalog.cs`
  - `v2rayN/ServiceLib/Manager/Zapret2OptimizationManager.cs`
  - `v2rayN/ServiceLib/Manager/Zapret2ProfileManager.cs`
  - `v2rayN/ServiceLib/Manager/Zapret2RelayNodeBuilder.cs`
  - `v2rayN/Zapret2Helper/Program.cs`
  - `v2rayN/Zapret2Runtime/**`
  - `v2rayN/SlipNetRuntime/**`
- When runtime route semantics change, inspect and coordinate `CoreManager.cs`, `ProcessService.cs`, `AppEvents.cs`, the relevant manager, profile models, and profile/bypass view models.
- When SlipNet URI/profile behavior changes, coordinate `SlipNetFmt.cs`, `SlipNetManager.cs`, `SlipNetViewModel.cs`, profile models/view models, and all UI surfaces that display or select a profile.
- When Smart Test or connection acceptance changes, coordinate `ConnectionLabManager.cs`, result/progress DTOs, `BypassLabViewModel.cs`, `ProfilesViewModel.cs`, and the corresponding `ServiceLib.Tests/Manager/*` tests.
- When lifecycle/proxy/TUN ownership changes, coordinate `LifecycleGuardManager.cs`, `LifecycleHelper/Program.cs`, system-proxy handlers, process shutdown paths, and durable state handling.
- When defaults/runtime policy change, coordinate `PrivateDefaultProfileSeeder.cs`, `PrivateDefaultRuntimePolicyManager.cs` when present in the behavioral ref, seed/default files, and tests.
- When GitHub Actions behavior changes, inspect all reusable/calling workflows under `.github/workflows/**`; do not patch only one caller if a reusable workflow owns the behavior.

## Windows behavioral contracts to preserve in Android

- Use SOCKS port `10809` as the V2App canonical fallback authority. Do not reintroduce scattered `10808` or other magic fallback values.
- Reserve and own local test/listen ports until handoff. Do not implement “find a free port, close it, then later bind it” races.
- Persist crash-sensitive runtime state atomically with a temporary file and replacement/backup strategy. Preserve corrupt state for diagnosis when recovery fails.
- Track the live route by explicit node identity plus strategy identity and required process dependencies. Do not infer the live route from a global “core is running” boolean.
- Keep current live state separate from the last Smart Test state/evidence. A selected route, a tested route, and a live connected route are different states.
- Declare connection success only after the local SOCKS endpoint is ready and validated egress succeeds. On timeout/failure, stop the candidate and restore the previous route.
- Isolate Direct measurements from Zapret packet-filter measurements. Preserve an already-running user route during tests whenever isolation is possible.
- Use per-flow Zapret isolation/relay/session ownership for concurrent tests. Classify setup/isolation/acceptance failures with stage and evidence instead of collapsing them into generic failure.
- Guarantee cleanup of optimization sessions, relays, reserved ports, temporary processes, and temporary state in failure and cancellation paths.
- Validate Zapret2 Lua/desync expressions against an explicit supported policy. Do not pass arbitrary unvalidated expressions to privileged/native execution.
- Repair only intended TLS chain-trust gaps. Never bypass hostname validation or unrelated TLS policy errors.
- Record lifecycle stages in durable logs in addition to transient UI updates.
- Use one canonical display-name/masking path across profile list, selector, bypass lab, domain resolver, and status surfaces. Never expose raw SlipNet URI material where the Windows reference masks it.
- Attribute traffic counters and live status to the actual active logical strategy/route, not merely to the parent profile.

## Android parity rules

- Before implementation, recover the old Android source if a verifiable artifact/repository becomes available. If it cannot be recovered, establish a new Android target explicitly and document that it is a behavioral reimplementation, not a continuation of unseen source.
- Port behavioral contracts, state machines, validation rules, failure classification, cleanup semantics, and user-visible truthfulness. Do not mechanically translate C# classes or Windows-specific APIs.
- Keep Android platform-specific root/VPN/process/network integration behind explicit adapters so behavior can be tested independently from the device boundary.
- Package and validate the target native ABI `armeabi-v7a` explicitly. Inspect the final APK for the expected ABI layout and native binaries.
- Do not claim ARMv7 acceptance from an x86/x86_64 emulator alone.
- Without a physical phone, split hosted acceptance into:
  - accelerated Android emulator instrumentation/integration tests for application lifecycle, UI/state, networking, process supervision, and root-required paths on a debuggable/root-capable non-Play system image;
  - explicit `armeabi-v7a` APK/native binary validation and execution coverage where feasible through Android ARM translation or an ARM/QEMU/native boundary;
  - exact-SHA packaging checks on the final APK.
- Treat hardware-specific behavior that cannot be proven in hosted CI as an explicit residual limitation. Do not silently mark it proven.

## GitHub Actions execution policy

- Run every executable repository verification, test, compile, build, package, signing, and release operation in GitHub Actions.
- On the Developer Runner/server, limit work to source inspection, editing, Git/source-state operations, documentation, and non-executable sanitation. Do not run Gradle, dotnet test/publish, compiler/linker, emulator, APK build, package, or project test commands locally.
- During iteration, dispatch only the smallest hosted gate invalidated by the change.
- Before a canonical APK build, freeze the exact source SHA and require one full hosted verification for that SHA.
- Build the canonical APK once from the verified SHA. Promote/release the same bytes; do not rebuild unchanged source for release.
- Preserve dependency/build/emulator caches unless evidence shows corruption or unsafe staleness. Artifact cleanup does not authorize indiscriminate cache deletion.

## GitHub Actions storage policy

- Set short retention on intermediate uploaded artifacts; default to `retention-days: 1` unless a specific debugging need requires longer.
- Delete consumed intermediate artifacts after downstream verification/promotion when the workflow can do so safely.
- Keep only the canonical final APK/release artifact required for delivery or the explicitly requested debugging evidence.
- Prefer an `always()` cleanup job for temporary/intermediate artifacts when cleanup must occur after failed as well as successful jobs.
- Add a bounded scheduled/manual cleanup path for old completed workflow artifacts/runs if repository retention alone is insufficient.
- Do not delete the artifact currently required by a downstream job, release, provenance check, or user download.
- Do not delete caches after every build.

## Evidence and testing rules

- Add or update hosted tests for every changed behavioral contract. Reuse the Windows correction tests as semantic examples, not as code to copy blindly.
- Require tests for port ownership, readiness/egress acceptance, route identity, process-exit invalidation, cleanup after cancellation/failure, durable-state recovery, display/masking, and test-state/live-state separation when the corresponding Android surface exists.
- Keep failure evidence structured enough to distinguish preparation, isolation, readiness, egress, runtime, cleanup, and validation failures.
- Use exact commit SHA, workflow run/job identity, and artifact identity when recording acceptance evidence.
- Do not describe a build/test as successful without the corresponding GitHub Actions evidence.

## Decision rules

- If Windows refs disagree, prefer `8187ad0` behavior unless later verified source evidence explicitly supersedes it.
- If a Windows implementation detail is platform-specific, preserve the observable contract and safety invariant, not the Windows API shape.
- If Android old source appears later, compare it against the parity authority before editing; do not assume its existing behavior is correct.
- If hosted emulator behavior conflicts with ARMv7/native behavior, treat the conflict as unresolved until the ABI-specific boundary is explained and tested.
- If a requested change risks overwriting user/system network state, require explicit ownership tracking and restore only state still owned by the app.
- If a test cannot preserve an existing live route, report an isolation limitation instead of mutating the live route silently.

## Allowed examples

- Add an Android route-state model keyed by profile/node plus strategy and invalidate it on supervised process death.
- Add a GitHub Actions job that builds `armeabi-v7a`, verifies APK native entries, then runs emulator instrumentation in a separate job.
- Add `retention-days: 1` to intermediate artifacts and delete them after the canonical APK has been retained.
- Reuse the verified 10809 default through one Android configuration authority.

## Prohibited examples

- Do not run a local/server Gradle or .NET build to “quickly check” a change when GitHub Actions is available.
- Do not port from `main` while ignoring the five post-final correction commits on `8187ad0`.
- Do not call a route “connected” because a core process exists or because a Smart Test passed earlier.
- Do not allocate parallel test ports by probing a free port and releasing it before the consumer binds.
- Do not use a Play Store emulator image as the assumed root-capable CI target.
- Do not declare ARMv7 compatibility only because an x86_64 emulator test passed.
- Do not retain every Actions build artifact indefinitely.
