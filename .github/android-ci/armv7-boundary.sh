#!/usr/bin/env bash
set -euo pipefail
sudo apt-get update -qq
sudo apt-get install -y qemu-user
READELF="$NDK_HOME/toolchains/llvm/prebuilt/linux-x86_64/bin/llvm-readelf"
for native in V2rayNG/app/libs/armeabi-v7a/*.so; do
  "$READELF" -h "$native" | grep -E 'Class:|Machine:'
  "$READELF" -h "$native" | grep -q 'ELF32'
  "$READELF" -h "$native" | grep -q 'ARM'
  "$READELF" -l "$native" | grep -E 'INTERP|Requesting' || true
  "$READELF" -d "$native" | grep NEEDED || true
done
# Xray's ARMv7 shared library is shipped inside the pinned AAR.
unzip -p V2rayNG/app/libs/libv2ray.aar jni/armeabi-v7a/libgojni.so > "$RUNNER_TEMP/libgojni-armv7.so"
"$READELF" -h "$RUNNER_TEMP/libgojni-armv7.so" | grep -q 'ELF32'
"$READELF" -h "$RUNNER_TEMP/libgojni-armv7.so" | grep -q 'ARM'
"$READELF" -l V2rayNG/app/libs/armeabi-v7a/libzapret2_nfqws.so | grep -F '/system/bin/linker'
chmod +x V2rayNG/app/libs/armeabi-v7a/libslipnet_exec.so
timeout 30 qemu-arm V2rayNG/app/libs/armeabi-v7a/libslipnet_exec.so --version | grep -F 'slipnet v2.5.5'
timeout 30 qemu-arm V2rayNG/app/libs/armeabi-v7a/libslipnet_exec.so --help 2>&1 | grep -F 'Usage:'
# Exercise ARMv7 parser/failure cleanup, not just ELF recognition.
timeout 30 qemu-arm V2rayNG/app/libs/armeabi-v7a/libslipnet_exec.so slipnet-enc://invalid-ci-fixture > "$RUNNER_TEMP/armv7-invalid.log" 2>&1 || test "$?" -eq 1
grep -Ei 'error|invalid|decode|decrypt' "$RUNNER_TEMP/armv7-invalid.log"
sha256sum V2rayNG/app/libs/armeabi-v7a/*.so "$RUNNER_TEMP/libgojni-armv7.so"
