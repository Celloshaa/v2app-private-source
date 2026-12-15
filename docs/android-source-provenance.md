# Android Source Provenance

Updated: 2026-12-15

## Host baseline

- Upstream: 2dust/v2rayNG
- Version: 2.3.13
- Commit: 01b4630fdd8ba8cebd8aad74683584823942871c
- Imported source: exact `V2rayNG/` subtree plus `compile-hevtun.sh` from that commit.

The previous Android implementation source/patch was not recoverable from the accessible GitHub repositories or current repository refs. The current Android tree is therefore an evidence-based reconstruction on the already-approved pinned host baseline, not a claim that old source bytes were recovered.

## Pinned native dependencies

- AndroidLibXrayLite repository: 2dust/AndroidLibXrayLite
- AndroidLibXrayLite commit: 76a6e2172210613fcb4aa32b6de55bcd9452ce43
- Decoy222-compatible AndroidLib upgrade is intentionally deferred to V3 Task 2 because the evaluated patterniha v26.12.15 release AAR is built with androidapi 29 while V2App retains minSdk 24.
- hev-socks5-tunnel release: 2.21.0
- hev-socks5-tunnel commit: 74a76b9eca60f34b72f333f8664d353a0c9adf20
- SlipNet repository: anonvector/SlipNet
- SlipNet CLI implementation/build baseline: 94b255f3bb376f4008988e582846d81f160d4ada
- SlipNet release family: v2.5.5

Do not silently update any of these refs during parity work.

## Recovered historical A6 evidence

Prior project evidence records an Android A6 implementation that reached implementation-complete/device-gated status and produced:

- APK name: `v2rayNG_2.3.13_armeabi-v7a.apk`
- APK SHA-256: `2ff42c563272955eaae7129160683bf17101ec375849bca7e634c8413c1100c8`
- embedded SlipNet runtime SHA-256: `6ed52a88889e6eacf74328d4192d085868d2a66b1bd497df870fd76c98f5c618`
- resolver data SHA-256: `6798aaf62ca0af5a17c51557c3f890adc8c6ea5c032f6f1a568178b683302064`

The old APK/evidence file itself is not currently available in the accessible repository/library, so these hashes are historical comparison evidence only. Do not claim byte-for-byte reproduction unless a newly built artifact actually matches.

Recovered A6 behavior includes:

- one existing v2rayNG/V2App VpnService only;
- native SlipNet CLI/core, not the upstream SlipNet Android application;
- opaque native SlipNet URI storage;
- SlipNet -> local SOCKS readiness -> Xray startup order;
- reverse cleanup;
- existing host Connect and Real Delay flows;
- GUI-originated bounded SlipNet scanning;
- ARMv7 APK production.

## Current reconstruction rules

- Preserve observable behavior and the latest corrected Windows invariants; do not mechanically translate Windows APIs.
- Do not add a second VpnService, root framework, network monitor, protocol parser, or scanner engine.
- Build native dependencies and all APK/test artifacts only in GitHub Actions.
- Keep intermediate artifacts short-lived; preserve useful dependency/build caches.
