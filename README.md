# RealMirror Hand Tracking

**A PICO hand-tracking client for RealMirror teleoperation.**

This Unity Android application reads 26 joints per hand through the PICO XR SDK
and streams their positions and rotations to a receiver over **UDP port 8090**,
targeting **60 updates per second**. The repository includes the Unity source,
a prebuilt APK, and a reproducible command-line build entry point.

![Conceptual illustration of PICO hand tracking streaming to a robotic hand](docs/images/realmirror-hand-tracking-overview.webp)

*Conceptual illustration, not an on-device screenshot.*

## Overview

```text
PICO hand tracking
        │
        ▼
PXR_HandTracking.GetJointLocations
        │  26 joints per hand: position + quaternion
        ▼
HandDataStreamer
        │  UDP :8090, target 60 Hz
        ▼
RealMirror receiver / custom robotics application
```

The application is a **hand-tracking source**, not a complete robot-control
stack. Robot-side coordinate conversion, control mapping, and safety behavior
belong to the receiving application.

### Features

- Left and right hand tracking through `PXR_HandTracking`.
- 26 position/quaternion pairs per hand in a compact binary datagram.
- External server configuration without rebuilding the APK.
- PICO hand visualization based on Unity XR Interaction Toolkit samples.
- Unity batch-mode Android builds with source-layout validation.
- No private signing keys or machine-specific toolchain paths in the repository.

## Requirements

| Item | Requirement |
| --- | --- |
| Device | A PICO headset with hand tracking supported by PICO Unity Integration SDK 3.3.1 |
| Android | Minimum SDK 29; ARM64 |
| Network | The headset and receiver must be reachable over the local network; inbound UDP 8090 must be allowed on the receiver |
| Unity editor | **2022.3.62f2c1** with Android Build Support and IL2CPP |
| Android build tools | JDK 11, Android SDK 36, Build Tools 34.0.0, NDK 23.1.7779620 |

The exact PICO model/OS compatibility matrix has not been established by
on-device testing yet. Do not interpret successful compilation as certification
for a particular headset.

## Quick start

### 1. Install the prebuilt APK

Connect the headset with ADB enabled, then run from the repository root:

```bash
adb devices
adb install -r realmirror_hand_tracking.apk
```

The application ID is `com.PICOcompany.hand_tracking`.

A debug-signed rebuild cannot update an installation signed with a different
key. If Android reports a signature conflict, uninstall the existing app before
installing the rebuild. This also removes its app-local configuration.

### 2. Configure the receiver address

The client reads this file once at startup:

```text
Application.persistentDataPath/server_config.txt
```

On Android this is normally:

```text
/sdcard/Android/data/com.PICOcompany.hand_tracking/files/server_config.txt
```

The file contains **only the receiver's IP address**, for example:

```text
192.168.1.105
```

Create `server_config.txt` locally with your receiver's address and copy it to
the headset:

```bash
printf '%s\n' '192.168.1.105' > server_config.txt
adb push server_config.txt \
  /sdcard/Android/data/com.PICOcompany.hand_tracking/files/server_config.txt
```

If the file is absent, the first launch creates it with the default address
`192.168.1.105`. Change that address to your receiver, then restart the app.
The destination port is fixed at **8090** in the current client.

### 3. Start the receiver and launch the app

Start your UDP receiver before launching the client. For the RealMirror robot
stack, follow the [RealMirror repository](https://github.com/terminators2025/RealMirror)
instructions for its hand-tracking controller and UDP configuration.

On the headset, enable hand tracking in the PICO system settings and grant the
permission if the OS requests it. Launch `hand_tracking`, hold your hands in
front of the headset, and confirm that the receiver gets datagrams.

The protocol has no discovery or handshake: the client sends to the configured
address without waiting for a receiver response.

## UDP data format

Each hand is sent in a separate datagram when its joint locations are available.
`BinaryWriter` serializes values in little-endian order.

| Field | Type | Size | Meaning |
| --- | --- | ---: | --- |
| Hand ID | `uint8` | 1 byte | `0` = left, `1` = right |
| Joint records | 26 × 7 `float32` | 728 bytes | Position `(x,y,z)`, then quaternion `(x,y,z,w)` |
| **Total** | | **729 bytes** | One hand per datagram |

For joint `i` in `0..25`, its record starts at byte `1 + i * 28`. Joint indices
follow the PICO SDK: palm `0`, wrist `1`, thumb tip `5`, index tip `10`, middle
tip `15`, ring tip `20`, and little tip `25`.

The payload is **binary, not JSON**. It currently has no timestamp, sequence
number, protocol version, or reliability flag. Left/right packets are
independent. The 60 Hz rate is a frame-based scheduling target, not a guarantee
of hard real-time delivery. The wire format uses PICO SDK coordinates; any
robot-space conversion is the receiver's responsibility.

See [`HandDataStreamer.cs`](hand_tracking/Assets/RealMirror/Scripts/HandDataStreamer.cs)
for the authoritative implementation.

## Build from source

Install the toolchain outside this repository, then run:

```bash
export UNITY_EDITOR=/path/to/Unity-2022.3.62f2c1/Unity
export ANDROID_HOME=/path/to/android-sdk
export ANDROID_NDK_HOME="$ANDROID_HOME/ndk/23.1.7779620"
export JAVA_HOME=/path/to/jdk-11

./scripts/build_android.sh > build/unity_build.log 2>&1
```

The result is written to:

```text
build/realmirror_hand_tracking_debug.apk
```

The build uses Unity's Android debug signing key. It does not contain or reuse
the original distributor's private signing key, so the rebuilt APK has a
different signature and hash.

See [the complete Android build guide](docs/BUILD_ANDROID.md) for proxy setup,
output overrides, package inspection, and signature verification.

## Project layout

```text
.
├── realmirror_hand_tracking.apk   # Prebuilt distribution
├── hand_tracking/                 # Unity project root
│   ├── Assets/RealMirror/         # Application scene, runtime, and build code
│   ├── Assets/Samples/            # Imported XRI/XR Hands assets used by the scene
│   ├── Assets/Resources/          # PICO settings and runtime resources
│   ├── Packages/                  # Dependency manifest and resolved lockfile
│   └── ProjectSettings/           # Unity project/build settings
├── scripts/                       # Build and source-layout validation
└── docs/                          # Detailed documentation and illustrations
```

`Assets/Samples/` contains runtime dependencies, not disposable examples.
`Assets/RealMirror/` contains the application's own production scene and code.
See [PROJECT_LAYOUT.md](docs/PROJECT_LAYOUT.md) for ownership and dependency
rules.

## Validation and current status

Check the source layout without launching Unity:

```bash
python3 scripts/validate_project.py
```

The validator checks scene paths and GUIDs, Unity metadata, PICO settings,
package pins, and generated-file boundaries.

Verified from a source-only copy with no `Library/` cache:

- Unity Android build completed successfully.
- The APK contains ARM64 IL2CPP code and `global-metadata.dat`.
- `com.picovr.permission.HAND_TRACKING` and the `handtracking` metadata are present.
- ZIP integrity and Android debug-signature checks passed.

Not yet verified on a headset:

- PICO model/OS compatibility.
- Hand-tracking behavior and visualization.
- End-to-end UDP packet rate, packet loss, and receiver compatibility.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Receiver gets no packets | Receiver IP in `server_config.txt`, app restart after editing, same-network routing, host firewall, and UDP 8090 listener |
| Hands are visible but no data arrives | PICO system hand-tracking setting, runtime permission, and receiver logs |
| Rebuilt APK loses hand tracking | Use the supplied build entry point and verify the permission and metadata using `docs/BUILD_ANDROID.md` |
| Datagrams have an unexpected size | Expect exactly 729 bytes per hand for the current 26-joint format |
| Install reports a signature conflict | Remove the installation signed with the other key before installing the debug rebuild |
| Unity cannot resolve packages | Check network/proxy access and confirm that the PICO Git URL and lockfile are unchanged |

For device-side diagnosis, inspect logs while reproducing the issue:

```bash
adb logcat -s Unity:V
```

## Dependencies

- [PICO Unity Integration SDK](https://github.com/Pico-Developer/PICO-Unity-Integration-SDK),
  version 3.3.1, pinned to commit
  `75f5ff2bb5b042418365f31249fd4a015c317d7f`.
- [Unity XR Interaction Toolkit](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@2.6/manual/index.html),
  version 2.6.5.
- [Unity XR Hands](https://docs.unity3d.com/Packages/com.unity.xr.hands@1.5/manual/index.html),
  version 1.5.1.

## Licensing

Newly authored RealMirror source and documentation are provided under
[Apache License 2.0](LICENSE). Imported Unity samples, PICO software, and the
upstream application-derived assets retain their respective terms. The
upstream source did not include a standalone license grant; review
[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) and the included original
license texts before redistribution.
