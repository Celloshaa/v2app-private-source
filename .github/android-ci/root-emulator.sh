#!/usr/bin/env bash
set -euo pipefail
ADB_BIN="$(command -v adb)"
adb() { timeout --kill-after=5s 20s "$ADB_BIN" "$@"; }
runtime_diagnostics() {
  result=$?
  if [ -n "${app_log_pid:-}" ]; then kill "$app_log_pid" 2>/dev/null || true; fi
  if [ "$result" -ne 0 ]; then
    python3 "$GITHUB_WORKSPACE/.github/android-ci/test-report.py" || true
    adb logcat -d -b crash || true
    tail -n 160 "$RUNNER_TEMP/app-runtime.log" 2>/dev/null || true
  fi
  exit "$result"
}
trap runtime_diagnostics EXIT
echo 'Runtime boundary: root adapter'
adb root
adb wait-for-device
adb shell setenforce 0
# Bind a client for a genuine uid0 root daemon over the image's su.
# Install into init/zygote mount namespaces before Android forks the test app.
CLANG="$NDK_HOME/toolchains/llvm/prebuilt/linux-x86_64/bin/x86_64-linux-android24-clang"
"$CLANG" -D_GNU_SOURCE -Wall -Wextra -Werror -O2 .github/android-ci/su-bridge.c -o "$RUNNER_TEMP/ci-su"
adb push "$RUNNER_TEMP/ci-su" /data/local/tmp/v2app-ci-su
adb shell chown 0:0 /data/local/tmp/v2app-ci-su
adb shell chmod 755 /data/local/tmp/v2app-ci-su
adb shell nsenter -t 1 -m -- /data/local/tmp/v2app-ci-su --daemon
SU_PATH="$(adb shell 'command -v su' | tr -d '\r')"
test -n "$SU_PATH"
adb shell sh <<'ANDROID_ROOT'
set -eu
su_path="$(command -v su)"
for root_pid in 1 $(pidof zygote zygote64 usap32 usap64); do
  echo "CI root bridge namespace: pid=$root_pid $(readlink /proc/$root_pid/ns/mnt)"
  nsenter -t "$root_pid" -m -- mount --bind /data/local/tmp/v2app-ci-su "$su_path"
  nsenter -t "$root_pid" -m -- mount -o remount,bind,suid "$su_path"
  nsenter -t "$root_pid" -m -- stat -c '%a %u:%g %d:%i %n' "$su_path"
  test "$(nsenter -t "$root_pid" -m -- stat -c '%d:%i' "$su_path")" = "$(stat -c '%d:%i' /data/local/tmp/v2app-ci-su)"
done
ANDROID_ROOT
test "$(adb shell "su -c 'id -u'" | tr -d '\r')" = 0
adb shell "su -c 'id; test -c /dev/net/tun; iptables -t mangle -L >/dev/null'"
# Real local SSH transport for the packaged SlipNet CLI (disposable credentials).
echo 'Runtime boundary: owned SSH fixture'
sudo apt-get install -y openssh-server
sudo useradd -m -s /bin/bash v2app-ci
printf 'v2app-ci:ci-transport-only\n' | sudo chpasswd
sudo mkdir -p /run/sshd
cat > "$RUNNER_TEMP/v2app-sshd.conf" <<CONFIG
Port 22222
ListenAddress 127.0.0.1
HostKey /etc/ssh/ssh_host_ed25519_key
PasswordAuthentication yes
KbdInteractiveAuthentication no
UsePAM no
AllowUsers v2app-ci
PidFile $RUNNER_TEMP/v2app-sshd.pid
CONFIG
sudo /usr/sbin/sshd -f "$RUNNER_TEMP/v2app-sshd.conf"
adb reverse tcp:22222 tcp:22222
cd V2rayNG
echo 'Runtime boundary: Android instrumentation'
# Cached disposable AVDs can contain an app signed before the CI key was retained.
# Upgrade/data-retention acceptance still happens later within this same run.
for ci_package in com.v2ray.ang.fdroid.test com.v2ray.ang.fdroid; do
  if adb shell pm path "$ci_package" | grep -q '^package:'; then adb uninstall "$ci_package"; fi
done
timeout --kill-after=5s 11m "$ADB_BIN" logcat -v threadtime -s com.v2ray.ang.fdroid:V GoLog:V TestRunner:V AndroidRuntime:E > "$RUNNER_TEMP/app-runtime.log" &
app_log_pid=$!
runner_args=()
if [ -n "${ANDROID_TEST_FILTER:-}" ]; then
  runner_args+=("-Pandroid.testInstrumentationRunnerArguments.class=$ANDROID_TEST_FILTER")
fi
if [ -n "${ANDROID_TEST_EXCLUDE:-}" ]; then
  runner_args+=("-Pandroid.testInstrumentationRunnerArguments.notClass=$ANDROID_TEST_EXCLUDE")
fi
timeout --signal=INT --kill-after=20s 10m ./gradlew --build-cache -PABI_FILTERS=x86_64 connectedFdroidDebugAndroidTest \
  -Pandroid.injected.androidTest.leaveApksInstalledAfterRun=true "${runner_args[@]}"
python3 "$GITHUB_WORKSPACE/.github/android-ci/test-report.py"

# Exercise replacement/upgrade installation using the same signed debug bytes.
if [ "${RUN_UPGRADE_ACCEPTANCE:-false}" = true ]; then
  echo 'Runtime boundary: replacement installation'
  APK="$(find app/build/outputs/apk/fdroid/debug -name '*x86_64*.apk' -print -quit)"
  test -n "$APK"
  adb install -r "$APK"
  test "$(adb shell run-as com.v2ray.ang.fdroid cat files/ci-upgrade-marker | tr -d '\r')" = v2app-data-retained
  adb shell am start -W -n com.v2ray.ang.fdroid/com.v2ray.ang.ui.main.MainActivity
fi
