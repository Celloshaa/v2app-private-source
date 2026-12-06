#!/usr/bin/env bash
set -euo pipefail
# Emulator enforces a 6 GiB data image on API24+ and checks 1.2x free space.
# Recover space only after the demonstrated hosted disk failure, without touching
# Android toolchains, Gradle/native/dependency caches or existing AVD state.
avd_dir="${ANDROID_AVD_HOME:-$HOME/.android/avd}"
available() { df -B1 --output=avail "$avd_dir" | tail -n 1 | tr -d ' '; }
# Emulator requires 7.2 GiB for its 6 GiB image; retain additional working headroom.
required=$((8 * 1024 * 1024 * 1024))
df -h "$avd_dir"
if [ "$(available)" -lt "$required" ]; then
  test "${GITHUB_ACTIONS:-}" = true
  test "${RUNNER_ENVIRONMENT:-}" = github-hosted
  if [ -d /usr/share/dotnet ]; then
    du -sm /usr/share/dotnet
    # This Android-only job never invokes .NET; this is preinstalled VM software.
    sudo rm -rf -- /usr/share/dotnet
  fi
fi
df -h "$avd_dir"
if [ "$(available)" -lt "$required" ]; then
  echo 'Insufficient emulator disk headroom after reclaiming unused runner software.' >&2
  exit 1
fi
