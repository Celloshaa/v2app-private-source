Android delivery boundaries
===========================

Use android-verify.yml with scope=contracts for changed JVM contracts, scope=runtime
for rooted lifecycle and UI iteration, scope=full once after source/version freeze,
and scope=canonical with verification_run_id set to that exact-SHA green full run.
Use runtime_filter=class#method to repeat only a demonstrated failed runtime scope,
or runtime_exclude=class#method to retain green evidence while exercising the remaining cases.
The full gate requires passing XML outcomes for all seven lifecycle/UI cases.
Assembled instrumentation runs through Android's am instrument protocol; exact
class/exclusion lists bypass the pinned AGP runner-argument comma truncation.
Canonical consumes the evidence and never invokes the test suite. Its sole delivery
ABI is armeabi-v7a. The signed release APK is retained with source/build/proof IDs,
APK SHA-256, native hashes and signing certificate details. An existing successful
canonical run prevents another canonical build for the same SHA.

The API35 non-Play google_apis emulator uses a disposable, genuinely uid0 root
daemon and a su client installed in init/zygote mount namespaces. Commands execute
outside Zygote's restricted capability bounding set, as with a real su service.
Root is asserted from the application as well as adb. The bridge and disposable SSH
credentials are CI fixtures only and are excluded from the delivery package.
The real pinned SlipNet CLI uses an SSH fixture for readiness, egress, supervision
and native worker-death tests. No owner credentials are required or logged.
The shared lifecycle tests cover root, proxy and VPN start/restart/rollback/stop.
The accepted runtime snapshot is written with AtomicFile for interrupted-switch
recovery. Structured lifecycle events use a bounded, fsynced journal under a shared
file lock; raw configurations, URIs and exception text are excluded from that journal.

The ARMv7 boundary checks ELF32/ARM and the Android loader/dependencies of staged
payloads and the pinned Xray AAR, and executes the ARMv7 SlipNet CLI through QEMU.
The canonical package check inspects all five required native files, sole-ABI ZIP
layout, Lua assets and installable APK signature. That is build-integrity evidence,
not another test-suite run or a rebuild of accepted bytes.

Native/Go/Gradle/emulator and private CI signing-key caches are preserved.
Intermediate APKs remain within their job and are not uploaded. Only the canonical
APK and provenance are uploaded. If Actions artifact storage rejects that upload,
the exact existing bytes are retained as private draft Release assets; no rebuild.
The private owner APK uses the cached Android CI signing identity. Keep its signer
fingerprint when planning future upgrades; cache eviction can require key recovery.

Limits / Not run
----------------
- Physical ARMv7 handset, owner Magisk prompt, vendor kernel and owner-network
  DNS/NoizDNS/VayDNS endpoints require device/network acceptance. Emulator and QEMU
  results must not be described as proving those hardware/network properties.
- TalkBack spoken output is not automated by this workflow. Compose semantics,
  touch/keyboard/D-pad activation, recreation, persistence and IME form access are
  covered by the UI instrumentation; speech quality requires TalkBack acceptance.
- Windows private defaults/default-imports.txt is absent from the source archive.
  The optional asset loader assigns measured WS early-data policy by canonical
  functional identity. Without that seed asset, no private seed policies or
  credentials are invented. Editable profile remarks never grant runtime policy.
