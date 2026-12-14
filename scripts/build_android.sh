#!/usr/bin/env bash
# Copyright 2026 RealMirror contributors
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
#
#     http://www.apache.org/licenses/LICENSE-2.0
#
# Unless required by applicable law or agreed to in writing, software
# distributed under the License is distributed on an "AS IS" BASIS,
# WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
# See the License for the specific language governing permissions and
# limitations under the License.
#
# Build the PICO hand-tracking client with a Unity editor installed outside
# this repository. The APK is signed with Unity's debug key, not the author's
# private signing key.
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT_PATH="${REALMIRROR_UNITY_PROJECT:-$REPO_ROOT/hand_tracking}"
UNITY_EDITOR="${UNITY_EDITOR:?Set UNITY_EDITOR to the Unity 2022.3.62f2c1 executable}"
export REALMIRROR_APK_OUTPUT="${REALMIRROR_APK_OUTPUT:-$REPO_ROOT/build/realmirror_hand_tracking_debug.apk}"
export ANDROID_HOME="${ANDROID_HOME:?Set ANDROID_HOME to the Android SDK directory}"
export ANDROID_SDK_ROOT="$ANDROID_HOME"
export ANDROID_NDK_HOME="${ANDROID_NDK_HOME:?Set ANDROID_NDK_HOME to the r23b directory}"
export ANDROID_NDK_ROOT="$ANDROID_NDK_HOME"
export JAVA_HOME="${JAVA_HOME:?Set JAVA_HOME to the Unity-compatible JDK}"
export GRADLE_USER_HOME="${GRADLE_USER_HOME:-$REPO_ROOT/.gradle}"
export UPM_NPM_CACHE_PATH="$REPO_ROOT/.upm/npm"
export UPM_CACHE_ROOT="$REPO_ROOT/.upm"
mkdir -p "$(dirname "$REALMIRROR_APK_OUTPUT")" "$GRADLE_USER_HOME" "$UPM_NPM_CACHE_PATH" "$UPM_CACHE_ROOT"

exec "$UNITY_EDITOR" \
  -batchmode \
  -nographics \
  -projectPath "$PROJECT_PATH" \
  -buildTarget Android \
  -executeMethod RealMirrorBuild.BuildAndroid \
  -logFile -
