#!/usr/bin/env bash
set -euo pipefail
APK="$(find V2rayNG/app/build/outputs/apk/fdroid/release -name '*armeabi-v7a*.apk' -print -quit)"
test -n "$APK"
mkdir -p delivery
cp "$APK" delivery/V2App-v2-android-armeabi-v7a.apk
python3 - <<'PY'
import zipfile
p='delivery/V2App-v2-android-armeabi-v7a.apk'
with zipfile.ZipFile(p) as z:
    names=set(z.namelist())
    expected={'libslipnet_exec.so','libzapret2_nfqws.so','libhevsockstun.so','libhev-socks5-tunnel.so','libgojni.so'}
    assert all('lib/armeabi-v7a/'+name in names for name in expected), expected-names
    assert {name.split('/')[1] for name in names if name.startswith('lib/')} == {'armeabi-v7a'}
    assert all('assets/zapret2/'+name in names for name in ('zapret-lib.lua','zapret-antidpi.lua'))
    assert all('ci-su' not in name and 'su-bridge' not in name for name in names)
    for name in expected:
        data=z.read('lib/armeabi-v7a/'+name)
        assert data[:5] == b'\x7fELF\x01', name
        assert int.from_bytes(data[18:20],'little') == 40, name
PY
"$ANDROID_HOME/build-tools/37.0.0/apksigner" verify --verbose --print-certs delivery/V2App-v2-android-armeabi-v7a.apk > delivery/signature.txt
sha256sum delivery/V2App-v2-android-armeabi-v7a.apk | tee delivery/SHA256SUMS
