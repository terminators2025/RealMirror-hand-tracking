# Project layout

## Ownership and build layers

The repository is the release/build wrapper for one PICO application. The
Unity editor opens `hand_tracking/`, not the repository root.

```text
RealMirror-hand-tracking-application/
├── realmirror_hand_tracking.apk       # Tracked prebuilt distribution
├── scripts/
│   ├── build_android.sh               # Toolchain environment and build entry
│   └── validate_project.py            # Source-only structural checks
├── docs/                              # Build, layout, and research documents
└── hand_tracking/                     # Unity project root
    ├── Assets/
    │   ├── RealMirror/
    │   │   ├── Scenes/HandTracking.unity
    │   │   ├── Scripts/HandDataStreamer.cs
    │   │   └── Editor/RealMirrorBuild.cs
    │   ├── Samples/                   # Imported package assets used by the app
    │   ├── Resources/                 # PICO settings and runtime resources
    │   ├── XR/                        # XR loader and provider settings
    │   └── XRI/                       # XR Interaction Toolkit settings
    ├── Packages/
    │   ├── manifest.json              # Direct dependencies and Git commit pin
    │   └── packages-lock.json         # Resolved dependency graph
    └── ProjectSettings/               # Unity project/build configuration
```

`Assets/RealMirror/` contains the application's own scene, runtime code, and
editor build extension. `Assets/Samples/` contains imported XRI/XR Hands assets
that the production scene still references; these are not owned RealMirror
modules and are not safe to delete by name alone. The production scene and
script keep their original GUIDs when moved.

The external shell script owns environment variables, logs, caches, and output
paths. The C# editor extension owns Unity scene selection, PICO hand-tracking
settings, IL2CPP/ARM64 selection, and debug signing. This separation avoids
placing machine-specific paths or proxy settings in the Unity project.

## Source and generated files

Commit Unity assets together with their `.meta` files, the package manifest and
lockfile, and shared project settings. Keep these generated or private files
out of version control:

- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, and build outputs;
- `.gradle/`, `.upm/`, `.csproj`, `.sln`, and IDE-local directories;
- `ProjectSettings/Packages/` (user-level Settings Manager state);
- signing keys, licenses, and credentials.

The root `realmirror_hand_tracking.apk` is already tracked and remains the
prebuilt distribution. Newly built APKs are ignored and should be published as
separate release artifacts rather than silently replacing it.

## Dependency policy

The manifest pins PICO Unity Integration SDK 3.3.1 to full commit
`75f5ff2bb5b042418365f31249fd4a015c317d7f`; the lockfile records the same
resolution. Shader Graph, Input System, XR Hands, XRI, and PICO remain because
the production scene uses them directly or through its imported prefabs.
Unused collaboration/development, Timeline, Visual Scripting, and XR Device
Simulator content is excluded.

## Validation

Run `python3 scripts/validate_project.py` after moving assets or changing
packages. Resolve the package graph in Unity before expecting the lockfile
check to pass. After structural changes, also perform an Android build and
check the production scene, PICO hand-tracking permission, and `handtracking`
metadata as described in [BUILD_ANDROID.md](BUILD_ANDROID.md).
