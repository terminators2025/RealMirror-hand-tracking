# Third-party notices

The repository contains application code, imported Unity sample assets, and a
prebuilt binary. These parts do not all share one license. The Apache License
2.0 in `LICENSE` applies to the newly authored RealMirror source and
documentation; it does not replace the terms of any third-party work listed
below.

## Unity XR Interaction Toolkit 2.6.5

- Source: https://packages.unity.com/com.unity.xr.interaction.toolkit
- Package version: 2.6.5
- Imported assets: `hand_tracking/Assets/Samples/XR Interaction Toolkit/2.6.5/`
- Original license: [Unity-XRI-LICENSE.md](docs/licenses/Unity-XRI-LICENSE.md)
- Original notices:
  [Unity-XRI-THIRD-PARTY-NOTICES.md](docs/licenses/Unity-XRI-THIRD-PARTY-NOTICES.md)

The original Hands Interaction Demo scene was modified to create
`Assets/RealMirror/Scenes/HandTracking.unity`. The modifications simplify the
sample scene and add the hand-data streaming and PICO manager objects. The
original imported prefabs and assets remain in `Assets/Samples/` and retain
their Unity Companion License terms.

## Unity XR Hands 1.5.1

- Source: https://packages.unity.com/com.unity.xr.hands
- Package version: 1.5.1
- Imported assets: `hand_tracking/Assets/Samples/XR Hands/1.5.1/HandVisualizer/`
- Original license:
  [Unity-XR-Hands-LICENSE.md](docs/licenses/Unity-XR-Hands-LICENSE.md)
- Original notices:
  [Unity-XR-Hands-THIRD-PARTY-NOTICES.md](docs/licenses/Unity-XR-Hands-THIRD-PARTY-NOTICES.md)

The imported hand visualizer assets retain their Unity Package Distribution
License terms.

## PICO Unity Integration SDK 3.3.1

- Source: https://github.com/Pico-Developer/PICO-Unity-Integration-SDK
- Commit: `75f5ff2bb5b042418365f31249fd4a015c317d7f`
- Original license:
  [PICO-Integration-LICENSE.md](docs/licenses/PICO-Integration-LICENSE.md)

The SDK is a build-time Unity Package Manager dependency. Its package source
is not copied into this repository. The checked-in PICO project configuration
and the built APK interact with SDK APIs and native libraries; use of PICO
software and devices remains subject to the applicable PICO terms.

## Prebuilt APK and upstream application assets

The prebuilt `realmirror_hand_tracking.apk` and the application-derived Unity
project originate from the upstream hand-tracking application supplied for
RealMirror. The upstream source did not carry a standalone license grant. Its
inclusion does not assert that Apache License 2.0 replaces any pre-existing
rights or restrictions.

## Documentation illustration

`docs/images/realmirror-hand-tracking-overview.webp` is a generated conceptual
illustration, not a screenshot of PICO hardware or software. Product names are
used only to identify the target platform.
