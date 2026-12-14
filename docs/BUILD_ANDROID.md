# Android build

## Toolchain

Use the following baseline to reproduce the prebuilt application's Unity
version:

- Unity **2022.3.62f2c1** with Android Build Support and IL2CPP.
- OpenJDK 11 (Unity 2022.3 uses JDK 11 for the Android toolchain).
- Android SDK with platform 36 and Build Tools 34.0.0.
- Android NDK **23.1.7779620 (r23b)**.

Install the Unity editor and these tools outside this repository. Do not copy
Unity `Library/`, build directories, or private signing material into the
source tree.

## Build

From the repository root:

```bash
export UNITY_EDITOR=/path/to/Unity-2022.3.62f2c1/Unity
export ANDROID_HOME=/path/to/android-sdk
export ANDROID_NDK_HOME="$ANDROID_HOME/ndk/23.1.7779620"
export JAVA_HOME=/path/to/jdk-11

./scripts/build_android.sh > build/unity_build.log 2>&1
```

The script runs `RealMirrorBuild.BuildAndroid`, selects the enabled
`Assets/RealMirror/Scenes/HandTracking.unity` scene, and builds an ARM64 IL2CPP
APK at:

```text
build/realmirror_hand_tracking_debug.apk
```

Set `REALMIRROR_APK_OUTPUT` to choose another output path. Set
`GRADLE_USER_HOME` to keep Gradle's dependency cache outside the repository;
otherwise the ignored `.gradle/` directory is used. The build deliberately uses
Unity's Android debug signing key rather than the original author's keystore.

## Network proxy

Gradle reads proxy settings from `$GRADLE_USER_HOME/gradle.properties`:

```properties
systemProp.http.proxyHost=PROXY_HOST
systemProp.http.proxyPort=PROXY_PORT
systemProp.https.proxyHost=PROXY_HOST
systemProp.https.proxyPort=PROXY_PORT
systemProp.http.nonProxyHosts=localhost|127.0.0.1
systemProp.https.nonProxyHosts=localhost|127.0.0.1
```

If Android SDK detection stalls, test the SDK manager directly with its own
proxy arguments:

```bash
sdkmanager --list --proxy=http --proxy_host=PROXY_HOST --proxy_port=PROXY_PORT
```

## Verify

```bash
"$ANDROID_HOME/build-tools/34.0.0/aapt" dump badging \
  build/realmirror_hand_tracking_debug.apk
"$ANDROID_HOME/build-tools/34.0.0/apksigner" verify --print-certs \
  build/realmirror_hand_tracking_debug.apk
unzip -tq build/realmirror_hand_tracking_debug.apk
sha256sum build/realmirror_hand_tracking_debug.apk
```

The expected application ID is `com.PICOcompany.hand_tracking`, with minimum
SDK 29 and native libraries under `lib/arm64-v8a/`. Also verify that the PICO
build preprocessor retained the application's hand-tracking declarations:

```bash
"$ANDROID_HOME/build-tools/34.0.0/aapt" dump permissions \
  build/realmirror_hand_tracking_debug.apk | grep HAND_TRACKING
"$ANDROID_HOME/build-tools/34.0.0/aapt" dump xmltree \
  build/realmirror_hand_tracking_debug.apk AndroidManifest.xml | grep handtracking
```

The first command must include `com.picovr.permission.HAND_TRACKING`; the
second must include the `handtracking` metadata entry. A debug-signed rebuild
has a different signature and hash from the distributed prebuilt APK.
