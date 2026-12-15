# Windows Reference and Android Parity Authority

Last evidence refresh: 2026-12-01

## Purpose

This document is the durable technical evidence and behavioral contract for bringing the Android APK to parity with the latest proven V2App Windows implementation. It records source authority, feature evolution, corrections learned from Windows, Android acceptance requirements, and hosted-CI constraints. Shrimp remains the task/progress authority.

## 1. Source authority

### 1.1 Latest proven Windows behavior

Use the following order when behavior differs:

1. `origin/fix/w6r-canonical-refreeze-2026-10-28` tip `8187ad0`
2. frozen Windows v1 snapshot `c051f48118b4694f264e6eb9a6a43c9eba5d1af1`, tag `windows-v1-final-2026-10-28`
3. R4 recovery snapshot `5f190c9`, tag `windows-r4-recovery-2026-10-27`
4. original upstream `2dust/v2rayN` tag `7.25.6`, SHA `1883178b5f1e222b6c6db2782e7a3d989b7cc18f`

The five commits after the frozen v1 snapshot are part of the latest behavioral reference even though they are not on the frozen `main` snapshot:

- `d062bf1` — isolate corrected Windows SOCKS on 10809
- `b28b3be` — correct audited Windows runtime and acceptance paths
- `555638e` — persist SlipNet lifecycle stages in logs
- `d68aac6` — make live route state and SlipNet UI truthful
- `8187ad0` — unify truthful profile display surfaces

Do not use a future documentation-only `main` HEAD as evidence that runtime behavior superseded `8187ad0`.

### 1.2 Previous Windows reference

`5f190c9` is the previous R4 recovery snapshot. The raw R4-to-v1 diff reports 571 changed files because the recovery source lived under `R4_RECOVERY_SOURCE/**` and the final snapshot was normalized under `v2rayN/**`; that raw count is not a count of 571 independent functional changes.

### 1.3 Original source baseline

The repository still carries the upstream v2rayN README and declares version `7.25.6` in `v2rayN/Directory.Build.props`. GitHub tag evidence maps upstream `2dust/v2rayN` tag `7.25.6` to `1883178b5f1e222b6c6db2782e7a3d989b7cc18f`.

At that upstream ref, `v2rayN/ServiceLib/Manager` contains the normal v2rayN managers such as AppManager, CoreManager, CoreInfoManager, GroupProfileManager, PacManager, ProfileExManager, StatisticsManager and WebDavManager. It does not contain the V2App bypass, Connection Lab, SlipNet, Zapret2, domain-candidate, private-default, or lifecycle subsystem managers listed below.

## 2. Custom feature surface relative to upstream 7.25.6

### 2.1 Connection Lab and bypass strategy matrix

V2App adds an explicit connection-condition/strategy layer around a profile rather than treating a profile as one undifferentiated route.

Primary files:

- `ServiceLib/Manager/ConnectionLabManager.cs`
- `ServiceLib/Manager/BypassProfileManager.cs`
- `ServiceLib/Models/Dto/ConnectionLabModels.cs`
- `ServiceLib/ViewModels/BypassLabViewModel.cs`
- `v2rayN/Views/BypassLabWindow.xaml(.cs)`

Behavioral capabilities:

- enumerate Direct and bypass/Zapret conditions for a node;
- preserve strategy identity independently from node identity;
- run Smart Test per node/strategy pair;
- classify result state, stage, failure category, evidence and elapsed time;
- preserve the user's already-running route when a test can be isolated;
- refuse/mark an isolation limitation rather than silently changing a live route;
- connect only after readiness and validated egress acceptance;
- restore the previous route when a candidate fails or times out.

The old `BypassAutoTestManager.cs` existed in R4/frozen v1, but the audited post-final correction removed it and moved acceptance/testing authority into the corrected Connection Lab path. Android must not revive the superseded manager design simply because it exists in `c051f48`.

### 2.2 Domain candidate discovery

Historical Windows parity evidence:

- `DomainCandidateCatalog/domain-candidates.json`
- `ServiceLib/Manager/DomainCandidateResolverManager.cs`
- `ServiceLib/Models/Dto/DomainCandidateModels.cs`
- `ServiceLib/ViewModels/DomainResolverViewModel.cs`
- `v2rayN/Views/DomainResolverWindow.xaml(.cs)`

The Windows implementation established the product contract: profile-aware mutable hostname fields, candidate/result tracking, full selected-profile verification, and integration with the current profile. The old bundled catalog itself is **not** a V3 authority because it was a small blind list without provider evidence.

Android V3 intentionally replaces only that blind catalog source with `DomainProviderRegistry` + `domain-provider-catalog.json`: endpoint/provider classification comes from pinned CDN CIDR metadata; automatic candidates come only from the detected provider's pinned open-source feed; comma/newline user input remains first-class; an unknown provider disables automatic expansion instead of scanning arbitrary internet domains. Full-profile verification remains the final acceptance authority. Exact source pins and cache/fallback rules are documented in `docs/domain-provider-sources.md`.

### 2.3 SlipNet integration

Primary files/assets:

- `ServiceLib/Handler/Fmt/SlipNetFmt.cs`
- `ServiceLib/Manager/SlipNetManager.cs`
- `ServiceLib/ViewModels/SlipNetViewModel.cs`
- `ServiceLib/Properties/AssemblyInfo.SlipNet.cs`
- `v2rayN/Views/SlipNetWindow.xaml(.cs)`
- `SlipNetRuntime/slipnet.exe`
- `SlipNetRuntime/resolvers.txt`
- `SlipNetRuntime/UPSTREAM_PROVENANCE.json`

Capabilities/invariants:

- parse and validate SlipNet share/profile material;
- derive a safe profile display name from supported metadata;
- mask sensitive/raw URI material in list/select surfaces;
- supervise the SlipNet process and expose process exit as a runtime event;
- manage bridge/listen host and port semantics;
- emit and durably log lifecycle stages;
- couple the V2App route's liveness to both the core process and SlipNet process when SlipNet is required.

### 2.4 Zapret2 runtime integration

Primary files/assets:

- `ServiceLib/Manager/Zapret2Manager.cs`
- `ServiceLib/Manager/Zapret2ProfileManager.cs`
- `ServiceLib/Models/Dto/Zapret2ProfileDefinition.cs`
- `Zapret2Helper/Program.cs` and project/manifest
- `Zapret2Runtime/winws2.exe`
- `Zapret2Runtime/WinDivert.dll`, `WinDivert64.sys`
- `Zapret2Runtime/cygwin1.dll`
- `Zapret2Runtime/lua/zapret-antidpi.lua`
- `Zapret2Runtime/lua/zapret-lib.lua`
- provenance/license files

Capabilities include profile definitions/validation, runtime/helper lifecycle, filter/session preparation, integration into core startup, and cleanup.

### 2.5 Zapret2 optimization and per-flow isolation

These components were added between R4 and frozen v1:

- `Zapret2FlowRelay.cs`
- `Zapret2OptimizationCatalog.cs`
- `Zapret2OptimizationManager.cs`
- `Zapret2RelayNodeBuilder.cs`
- `Zapret2OptimizationResult.cs`
- `Zapret2OptimizationStrategy.cs`

The final design prepares per-flow test ownership instead of sharing one broad packet-filter state across unrelated candidates. It resolves the target address according to the selected profile's address-family policy, reserves relay/source-port capacity, builds an isolated relay node, prepares optimization sessions, starts batch sessions, runs the wave, and stops/disposes every session and relay in guaranteed cleanup paths.

This is a core lesson for Android: preserve per-flow ownership/isolation semantics even if the Android native mechanism differs from WinDivert/winws2.

### 2.6 Crash/lifecycle ownership

Primary files:

- `ServiceLib/Manager/LifecycleGuardManager.cs`
- `LifecycleHelper/Program.cs`
- system-proxy handlers
- core/process stop paths

V2App records ownership intent and prior proxy/TUN state so crash cleanup can restore only state that the application still owns. It does not blindly restore stale state over a newer external/user change.

Android parity must apply the same ownership principle to root/VPN/routing/firewall/process state.

### 2.7 Private default profile/runtime policy

Primary files:

- `PrivateDefaultProfileSeeder.cs`
- post-final `PrivateDefaultRuntimePolicyManager.cs`
- private default seed/import data and tests

The corrected runtime policy derives functional behavior from canonical profile identity rather than relying only on presentation labels. One concrete corrected behavior is profile-specific WebSocket early-data policy.

### 2.8 Runtime route truth and profile UI truth

The post-final correction turns route state into an explicit runtime object:

`RuntimeRoute(Process, PreProcess, NodeId, StrategyId, RequiresSlipNet)`

The runtime route exists only while all required process dependencies remain alive. `IsRouteRunning(nodeId, strategyId)` is the authority for whether that exact logical route is live.

Required semantics:

- selected != connected;
- last Smart Test PASS != currently connected;
- a global core process existing != the selected node/strategy being live;
- process or SlipNet exit invalidates live route state;
- traffic belongs to the actual active logical strategy;
- last-test state/stage/reason remain available separately from current live state;
- all profile display surfaces use the same canonical display-name and masking rules.

### 2.9 Security and validation hardening added after frozen v1

Added by the audited fix branch:

- `CloudflareTunnelTlsTrust.cs` — supports intended Cloudflare Origin trust-chain repair but never waives hostname or unrelated TLS policy errors;
- `DurableStateFile.cs` — atomic durable-state write/replacement plus backup/corrupt-copy handling;
- `OwnedLocalPortLease.cs` — actual loopback bind/ownership until handoff, removing free-port races;
- `PrivateDefaultRuntimePolicyManager.cs` — functional runtime policy authority for seeded/private defaults;
- `Zapret2LuaDesyncPolicy.cs` — strict supported-function/option validation before native/privileged use.

These are correctness/security requirements for Android, not optional Windows-only cleanup.

## 3. R4 -> frozen v1 -> corrected reference evolution

### R4 already had

- Bypass profile/test concepts
- Connection Lab
- domain candidate resolver
- lifecycle guard
- private-default seeding/preferences
- SlipNet manager plus scan/start models
- Zapret2 manager/profile manager

### Frozen v1 added or consolidated

- normalized source layout under `v2rayN/**`;
- per-flow Zapret2 relay and optimization architecture;
- optimization catalog/manager/result/strategy models;
- relay-node builder;
- expanded unit tests for domain resolution, SlipNet, Zapret2 manager/profile/optimization;
- packaged SlipNet and Zapret2 runtime/provenance assets;
- first-class BypassLab, DomainResolver and SlipNet UI surfaces.

### Corrected post-final reference added

- canonical SOCKS fallback 10809;
- owned-port leasing;
- atomic durable state/recovery;
- private-default runtime policy;
- strict Cloudflare tunnel TLS trust behavior;
- strict Zapret2 Lua/desync validation;
- route-preserving readiness + egress acceptance;
- corrected test isolation and per-flow ownership;
- durable SlipNet lifecycle logging;
- explicit node+strategy live route identity;
- process-exit-driven route invalidation;
- separation of last-test state from live state;
- logical traffic attribution;
- unified profile display/masking across all UI surfaces.

## 4. Detailed lessons from the post-final fixes

### 4.1 One port authority

`d062bf1` created `Global.DefaultSocksPort = 10809` and replaced fallback `10808` values in configuration and local-port lookup. A regression test proves the fallback when the SOCKS inbound is absent.

Android rule: define the equivalent authority once and test missing/incomplete config paths.

### 4.2 Port availability must mean ownership

The audited path replaced “find a free port” logic with `OwnedLocalPortLease`, which binds loopback immediately and holds the listener until handoff.

Android rule: reserve/own local ports across asynchronous startup. Do not expose a race window between discovery and bind.

### 4.3 Candidate startup is not acceptance

The corrected connect path:

1. starts the candidate;
2. determines the actual SOCKS endpoint;
3. waits for the SOCKS endpoint to become ready under a bounded cancellation timeout;
4. validates egress;
5. only then reports connected;
6. otherwise stops the candidate and restores the previous route.

Android acceptance must use the same shape.

### 4.4 Test isolation protects measurements and user state

Direct and Zapret tests run in separate phases so shared packet-filter state does not contaminate Direct measurements. Conditions that cannot be isolated while preserving the live route are classified as isolation limitations.

Android must never silently stop/change the user's route simply to produce a test result.

### 4.5 Cleanup is a correctness property

Optimization sessions and per-flow relays are stopped/disposed in `finally` paths. Reserved ports have explicit ownership/disposal. Failed setup produces structured preparation evidence.

Android needs the same cancellation/failure cleanup guarantees for root processes, VPN/TUN handles, iptables/nftables state, sockets, temporary files, and native workers.

### 4.6 Durable state must survive partial failure

`DurableStateFile` writes a fully flushed temporary file and replaces/moves it into place, with backup and corrupt-copy preservation.

Android persisted ownership/recovery state must be crash-safe; ordinary non-atomic JSON overwrite is insufficient for state used to restore privileged networking changes.

### 4.7 TLS repair must remain narrow

The Windows correction permits intended chain trust repair with bundled Cloudflare roots while preserving hostname and other TLS-policy failures.

Android must not replace this with “trust all certificates”, disabled hostname verification, or broad insecure callbacks.

### 4.8 Live state is different from historical test state

The previous implementation mixed selected/tested/running concepts. The fix tracks live route identity and preserves `LastTest*` independently. UI rows say CONNECTED only when that exact node/strategy is alive.

Android UI/state architecture should model these as distinct states from the beginning.

### 4.9 Observability must survive UI loss

SlipNet stages are written to durable logs as well as sent to the UI.

Android root/native lifecycle stages must be persisted to CI-capturable logs so failures can be diagnosed without a physical device.

### 4.10 Canonical presentation prevents contradictions and leakage

The final correction centralizes `GetDisplayName` and SlipNet URI masking so profile lists, selectors, BypassLab and DomainResolver agree.

Android must use the same single-source presentation rule.

## 5. Android source status

No Android project exists in the registered Windows repository:

- no `AndroidManifest.xml`;
- no Gradle settings/build files;
- no Kotlin/Java source tree.

Authenticated GitHub repository metadata searches for Android/APK/v2ray candidates returned no accessible Android project for this account.

Therefore Android implementation must begin with one of two evidence-based paths:

1. recover the old Android source from a verifiable artifact/repository if it becomes available; or
2. establish a new Android target and explicitly implement the Windows behavioral contracts.

Do not claim the old Android code was reviewed until it is actually recovered.

## 6. Hosted CI and no-phone validation architecture

### 6.1 Execution boundary

All executable verification/build/package operations belong in GitHub Actions. The Developer Runner/server is only for source inspection/editing, Git state, documentation and non-compiling sanitation.

The repository already follows this direction for Windows through `.github/workflows/test.yml` and build/package workflows.

### 6.2 Why not a full old ARM emulator

Current Android emulator guidance favors accelerated host-matching x86/x86_64 or arm64 system images; old full ARM emulators are not a reliable modern CI basis. Android 11 x86/x86_64 emulator system images have supported ARMv7 binary execution/translation, but that does not turn the emulator into a physical ARMv7 device and some ARMv7 binaries can still fail.

Therefore acceptance must be split by trust boundary rather than pretending one emulator proves everything.

### 6.3 Proposed GitHub Actions test matrix

Current GitHub-hosted Linux labels include x64 `ubuntu-24.04` / `ubuntu-26.04` and arm64 `ubuntu-24.04-arm` / `ubuntu-26.04-arm`. Prefer an x64 Linux runner with KVM for the accelerated Android emulator gate and an arm64 Linux runner only where it adds a meaningful native/architecture boundary; do not move emulator work to arm64 merely for label symmetry.

#### Gate A — Android unit/static contract tests

Run the narrow JVM/native-independent tests for route state, strategy identity, profile validation, cleanup state machines, display/masking, parsing, and failure classification.

#### Gate B — native/ABI build and inspection

Build the target native payload for `armeabi-v7a` explicitly. Verify:

- final APK contains expected `lib/armeabi-v7a/**` entries where native libraries are packaged normally;
- expected native executables/resources are present in the intended package location;
- ELF architecture/loader/dependency expectations match ARMv7;
- APK manifests/permissions/SDK constraints match the intended rooted-device target.

Use an ARM64 GitHub-hosted Linux runner and/or QEMU user-mode only where it provides a meaningful execution boundary for 32-bit ARM native components. Do not treat that as Android framework acceptance.

#### Gate C — accelerated Android emulator integration

Use a GitHub-hosted Linux runner with KVM and a maintained emulator action or equivalent SDK commands. Use a non-Play, debuggable/root-capable image where root-required integration is being tested. Verify root at runtime rather than assuming it.

Test:

- install/start/upgrade path;
- profile import/edit/display/masking;
- route state transitions;
- worker/process supervision and exit invalidation;
- SOCKS readiness and egress acceptance;
- cancellation/failure cleanup;
- VPN/root adapter behavior that is meaningful in the emulator;
- durable recovery after forced app/process termination;
- UI truthfulness during Smart Test vs live route;
- diagnostic log capture.

For ARM-only packaged components, an Android 11 x86/x86_64 image can be used as one compatibility exercise where ARM translation is available, but the workflow must report whether the ARM binary actually executed.

#### Gate D — final exact-SHA verification

After the implementation stabilizes:

1. freeze exact source SHA;
2. run one full hosted verification matrix;
3. build the canonical APK once;
4. verify the produced APK bytes/ABI/package metadata;
5. retain that exact APK for delivery;
6. do not rebuild unchanged source for release.

### 6.4 Residual limitation

Hosted CI can make the APK substantially testable without a phone, but it cannot honestly prove every hardware/kernel/vendor-specific behavior of the exact previous physical ARMv7 handset. Any such unprovable boundary must remain explicitly documented instead of being marked green by inference.

## 7. GitHub Actions storage/cleanup policy

Existing workflows use `actions/upload-artifact` without explicit `retention-days`, so they currently inherit repository/platform retention.

For the Android pipeline:

- use `retention-days: 1` for intermediate build/test artifacts unless a specific debugging reason requires more;
- delete consumed intermediate artifacts after downstream jobs have finished with them;
- use an `always()` cleanup job where failure paths would otherwise leak temporary artifacts;
- keep only the canonical final APK/release artifact and any explicitly requested evidence;
- add a bounded scheduled/manual cleanup workflow for old completed artifacts/runs if repository-level retention is not sufficient;
- do not delete Gradle/NDK/emulator dependency caches after every build; caches are acceleration, not build artifacts;
- never delete an artifact before its downstream consumer, provenance check or release step has completed.

GitHub currently supports repository retention down to one day for private repositories and exposes artifact deletion through the Actions REST API.

## 8. Acceptance checklist for Android parity

Android cannot be called behaviorally aligned until the applicable items below are proven in GitHub Actions:

- canonical SOCKS fallback behavior equivalent to Windows 10809 authority;
- explicit node/profile + strategy live route identity;
- process/native-worker death invalidates live route;
- selected, last-tested and connected states remain distinct;
- Direct and bypass/Zapret tests are isolated;
- existing live route is preserved or the test reports isolation limitation;
- candidate success requires endpoint readiness plus egress validation;
- previous route/state is restored on failed candidate acceptance;
- local test ports are owned/reserved until handoff;
- privileged/native sessions and relays clean up on success, failure and cancellation;
- durable privileged-state ownership/recovery survives interruption;
- profile/default runtime policy uses functional identity rather than display labels;
- desync/native arguments are explicitly validated;
- TLS hostname verification is never bypassed;
- SlipNet-equivalent/native lifecycle stages are present in durable logs;
- profile display and URI masking are canonical across screens;
- traffic is attributed to the actual live logical route;
- `armeabi-v7a` package/native checks pass;
- emulator integration checks pass on the selected rooted/debuggable CI image;
- final exact-SHA full verification passes;
- canonical APK is built once from that SHA;
- intermediate Actions artifacts are cleaned after consumption.

## 9. Evidence locations

Windows behavior evidence:

- Git refs listed in section 1.
- Custom managers and models under `v2rayN/ServiceLib/**`.
- Runtime/helper assets under `v2rayN/Zapret2Runtime/**`, `v2rayN/Zapret2Helper/**`, and `v2rayN/SlipNetRuntime/**`.
- UI surfaces under `v2rayN/v2rayN/Views/**`.
- behavioral tests under `v2rayN/ServiceLib.Tests/**`.
- hosted workflows under `.github/workflows/**`.

Current external platform evidence checked 2026-12-01:

- GitHub-hosted runner architectures: https://docs.github.com/en/actions/reference/runners/github-hosted-runners
- GitHub Actions artifact removal/retention: https://docs.github.com/en/actions/how-tos/manage-workflow-runs/remove-workflow-artifacts
- GitHub Actions artifact REST API: https://docs.github.com/en/rest/actions/artifacts
- Android NDK ABI reference: https://developer.android.com/ndk/guides/abis
- Android Emulator acceleration: https://developer.android.com/studio/run/emulator-acceleration
- Android Emulator release notes / ARM binary support history: https://developer.android.com/studio/releases/emulator
- maintained CI emulator runner reference: https://github.com/ReactiveCircus/android-emulator-runner

## 10. Current blockers and non-blockers

Blockers for Android implementation:

- the prior Android source is not currently available in this repository or accessible GitHub metadata;
- the old Windows Runner `arsham` is currently unreachable, so any unpushed source that existed only there cannot be inspected.

Not blockers for the current evidence baseline:

- the latest pushed/proven Windows behavior is reconstructable from the registered repository and fix branch;
- upstream 7.25.6 is pinned exactly;
- the Windows correction lessons and behavioral contracts are recoverable from source/tests;
- GitHub Actions provides suitable hosted x64 and arm64 Linux runners for a split validation matrix.

If `arsham` later returns or an Android archive appears, compare that evidence against this document and update only facts that are actually superseded.
