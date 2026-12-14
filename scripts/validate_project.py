#!/usr/bin/env python3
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
"""Validate the source-only Unity layout without importing the project."""

from __future__ import annotations

import json
import re
import subprocess
import sys
from pathlib import Path

PICO_COMMIT = "75f5ff2bb5b042418365f31249fd4a015c317d7f"
SCENE_GUID = "3ff35cecbcc52cc42945cf531638a60a"
HAND_STREAMER_GUID = "ae59a3992da93f9f38c396be16c9b83f"
PXR_MANAGER_GUID = "fd9f82377aeb9704193bd866d119aaa5"
BUILTIN_GUIDS = {
    "0000000000000000e000000000000000",
    "0000000000000000f000000000000000",
}
REMOVED_DIRECT_DEPENDENCIES = {
    "com.unity.collab-proxy",
    "com.unity.feature.development",
    "com.unity.timeline",
    "com.unity.visualscripting",
}


def check(condition: bool, message: str, errors: list[str]) -> None:
    if not condition:
        errors.append(message)


def read_text(path: Path) -> str:
    return path.read_text(encoding="utf-8")


def candidate_files(repo: Path) -> list[str]:
    result = subprocess.run(
        ["git", "-C", str(repo), "ls-files", "--cached", "--others", "--exclude-standard"],
        check=True,
        capture_output=True,
        text=True,
    )
    return [line for line in result.stdout.splitlines() if line]


def validate(repo: Path) -> list[str]:
    errors: list[str] = []
    project = repo / "hand_tracking"
    assets = project / "Assets"
    scene = assets / "RealMirror/Scenes/HandTracking.unity"
    streamer = assets / "RealMirror/Scripts/HandDataStreamer.cs"
    builder = assets / "RealMirror/Editor/RealMirrorBuild.cs"

    required = [
        scene,
        streamer,
        builder,
        assets / "Resources/PXR_ProjectSetting.asset",
        assets / "XR/Settings/PXR_Settings.asset",
        assets / "XR/XRGeneralSettingsPerBuildTarget.asset",
        project / "Packages/manifest.json",
        project / "Packages/packages-lock.json",
        project / "ProjectSettings/ProjectVersion.asset",
        project / "ProjectSettings/EditorBuildSettings.asset",
    ]
    for path in required:
        check(path.is_file(), f"Missing required source file: {path.relative_to(repo)}", errors)

    forbidden = [
        assets / "HandDataStreamer.cs",
        assets / "InspectorTest.cs",
        assets / "Scenes/SampleScene.unity",
        assets / "Editor/RealMirrorBuild.cs",
        assets / "Samples/XR Interaction Toolkit/2.6.4",
        assets / "Samples/XR Interaction Toolkit/2.6.5/Hands Interaction Demo/HandsDemoScene.unity",
    ]
    for path in forbidden:
        check(not path.exists(), f"Obsolete or misplaced source remains: {path.relative_to(repo)}", errors)

    if errors:
        return errors

    guid_to_asset: dict[str, Path] = {}
    for meta in assets.rglob("*.meta"):
        match = re.search(r"^guid:\s*([0-9a-f]{32})\s*$", read_text(meta), re.MULTILINE)
        if match:
            guid_to_asset[match.group(1)] = Path(str(meta)[:-5])
            check(Path(str(meta)[:-5]).exists(), f"Metadata has no asset: {meta.relative_to(repo)}", errors)

    check(
        guid_to_asset.get(HAND_STREAMER_GUID) == streamer,
        "HandDataStreamer GUID or path changed",
        errors,
    )
    check(guid_to_asset.get(SCENE_GUID) == scene, "Production scene GUID or path changed", errors)

    scene_references = set(re.findall(r"guid:\s*([0-9a-f]{32})", read_text(scene)))
    allowed_external = BUILTIN_GUIDS | {PXR_MANAGER_GUID}
    unresolved = scene_references - guid_to_asset.keys() - allowed_external
    check(not unresolved, f"Production scene has unresolved GUIDs: {sorted(unresolved)}", errors)
    check(HAND_STREAMER_GUID in scene_references, "Production scene does not reference HandDataStreamer", errors)

    build_settings = read_text(project / "ProjectSettings/EditorBuildSettings.asset")
    check(
        "path: Assets/RealMirror/Scenes/HandTracking.unity" in build_settings,
        "EditorBuildSettings does not use the RealMirror production scene",
        errors,
    )
    check(f"guid: {SCENE_GUID}" in build_settings, "EditorBuildSettings scene GUID is incorrect", errors)
    check("HandsDemoScene.unity" not in build_settings, "Official sample is still an enabled build scene", errors)

    project_settings = read_text(project / "ProjectSettings/ProjectSettings.asset")
    check(
        "templateDefaultScene: Assets/RealMirror/Scenes/HandTracking.unity" in project_settings,
        "Default scene still points to the removed SampleScene",
        errors,
    )
    check("androidUseCustomKeystore: 0" in project_settings, "Build source unexpectedly enables a custom keystore", errors)

    pico_settings = read_text(assets / "Resources/PXR_ProjectSetting.asset")
    check(re.search(r"^  handTracking: 1$", pico_settings, re.MULTILINE) is not None, "PICO handTracking is disabled", errors)

    version = read_text(project / "ProjectSettings/ProjectVersion.asset")
    check("m_EditorVersion: 2022.3.62f2c1" in version, "Unexpected Unity editor baseline", errors)

    manifest = json.loads(read_text(project / "Packages/manifest.json"))["dependencies"]
    check(
        manifest.get("com.unity.xr.picoxr", "").endswith(f"#{PICO_COMMIT}"),
        "PICO dependency is not pinned to the full commit in manifest.json",
        errors,
    )
    for name in REMOVED_DIRECT_DEPENDENCIES:
        check(name not in manifest, f"Unused direct dependency remains: {name}", errors)
    for name in ("com.unity.shadergraph", "com.unity.inputsystem", "com.unity.xr.hands"):
        check(name in manifest, f"Required direct dependency is missing: {name}", errors)

    lock = json.loads(read_text(project / "Packages/packages-lock.json"))["dependencies"]
    pico_lock = lock.get("com.unity.xr.picoxr", {})
    check(pico_lock.get("hash") == PICO_COMMIT, "PICO lockfile commit differs from the required baseline", errors)
    for name in REMOVED_DIRECT_DEPENDENCIES:
        check(name not in lock, f"Removed dependency remains in lockfile after resolution: {name}", errors)

    generated_parts = {"Library", "Temp", "Logs", "UserSettings", ".gradle", ".upm", "obj", "build"}
    for name in candidate_files(repo):
        path = Path(name)
        check(not generated_parts.intersection(path.parts), f"Generated path is a commit candidate: {name}", errors)
        check(path.suffix not in {".csproj", ".sln", ".keystore", ".jks"}, f"Generated/private file is a candidate: {name}", errors)

    for asset in assets.rglob("*"):
        if asset.name.endswith(".meta") or asset.name.startswith("."):
            continue
        meta = Path(f"{asset}.meta")
        check(meta.is_file(), f"Unity asset has no metadata: {asset.relative_to(repo)}", errors)

    return errors


def main() -> int:
    repo = Path(__file__).resolve().parent.parent
    errors = validate(repo)
    if errors:
        for error in errors:
            print(f"FAIL: {error}", file=sys.stderr)
        return 1
    print("PASS: RealMirror source layout, scene GUIDs, package pins, and generated-file boundaries are valid.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
