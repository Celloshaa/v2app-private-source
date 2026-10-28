# Windows R4 recovery source archive

This branch preserves the strongest recoverable source snapshot for the accepted R4 binary package.

- Upstream source base: v2rayN 7.25.6, commit 1883178b5f1e222b6c6db2782e7a3d989b7cc18f.
- R4 package phase: WUX6-HOTFIX-SMARTTEST-ISOLATION-DOMAIN-COLUMN-2026-10-27-R4.
- Exact original R4 dirty working tree was never committed or stashed before later W1-W6 work, so Git cannot reconstruct a byte-identical original source checkout.
- ServiceLib/ and v2rayN/ here are decompiled directly from the exact accepted R4 ServiceLib.dll and v2rayN.dll with ILSpy 9.1.0.7988.
- This is a recovery/debug snapshot, not a claim that decompiled files are byte-identical to the original handwritten C#/XAML source.
- The authoritative runnable R4 package remains outside this source branch at artifacts/V2App-Windows-Desktop-Final-2026-10-27-r4 and is intentionally preserved.
- R4 package ZIP SHA-256: 54f0fce805d1dfd9372a5fe902d75a956aa972c540a28d055641b1530aaa68f4.
- R4 v2rayN.dll: b73be0e4374dfb7c9d73962cb8b378615cbc280b79ce6f2f8203708429ac9f74.
- R4 ServiceLib.dll: fd2aa6c109d642047a668ad4ee9832566e16927467d42dbf30a238503b79768f.
