# jaomaisoftrobots

[![Unity](https://img.shields.io/badge/Unity-2021.3%20LTS%2B-black?logo=unity)](#requirements)
[![Render Pipeline](https://img.shields.io/badge/Render%20Pipeline-URP-blue)](#requirements)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)

Unity package and demo project for simulating and driving a three-section constant-curvature soft robot, ported from a MATLAB `showRobot` reference model.

<p align="center">
  <a href="https://jaomaitun-ctrl.github.io/jaomaisoftrobots-unity/viewer.html">
    <img src="docs/images/soft_robot_bend_demo.gif" alt="Animated render of the soft robot bending through several theta/phi poses via SetPose" width="480">
  </a>
  <br>
  <sub><code>SoftRobotConstantCurvature.SetPose()</code> cycling through a few bend configurations — same section → spacer → section → sensor chaining <code>RebuildRobot()</code> uses at runtime, rendered outside Unity for this preview.</sub>
  <br><br>
  <a href="https://jaomaitun-ctrl.github.io/jaomaisoftrobots-unity/viewer.html"><strong>🦾 Open the interactive 3D viewer</strong></a> — drag to orbit, scroll to zoom, sliders bend each section live in WebGL.
</p>

## Features

- Procedural tube mesh for three constant-curvature sections plus two spacer disks and a distal sensor, matching the MATLAB geometry exactly (see the parameter mapping table in the package README)
- `SoftRobotConstantCurvature` component — adjust theta/phi per section live in the Inspector, or drive it from code / an RL policy at runtime
- `SoftRobotPointToPointMover` — smooth ping-pong motion between two world points, handy for quick demos and sanity checks
- Auto-generated, ready-to-play URP demo scene — built automatically the first time the project opens in the editor, no manual scene setup required
- Static reference OBJ/MTL for tools and engines that only need the fixed default pose
- Python script that regenerates the reference OBJ from the same geometry used at runtime

## Contents

```
Assets/SoftRobot/
├── Editor/
│   ├── SoftRobotMenu.cs          # GameObject > 3D Object > Soft Robot (Constant Curvature)
│   ├── SoftRobotDemoSetup.cs     # Auto-builds Assets/Scenes/SoftRobotDemo.unity on editor load
│   └── SoftRobotUrpSetup.cs      # Soft Robot > Configure Universal Render Pipeline
├── Runtime/
│   ├── ConstantCurvatureMesh.cs          # Procedural tube mesh generation
│   ├── SoftRobotConstantCurvature.cs     # Component driving pose (theta/phi per section)
│   └── SoftRobotPointToPointMover.cs     # Ping-pong point-to-point demo motion
├── Models/SoftRobot_DefaultPose.obj(.mtl) # Pre-generated static reference pose
└── README.md                              # Full setup guide and MATLAB-to-Unity mapping

Assets/Scenes/SoftRobotDemo.unity   # Auto-generated demo scene (robot + ground + light + camera)
generate_reference_obj.py           # Regenerates the static reference OBJ/MTL
docs/viewer.html                    # Standalone WebGL preview (GitHub Pages), no Unity required
```

## Requirements

- Unity 2021.3 LTS or newer (this project is developed and tested on Unity `6000.5.6f1`)
- `Assets/SoftRobot/Runtime` uses only standard Unity APIs (`MonoBehaviour`, `MeshFilter`, `MeshRenderer`, etc.) — no Package Manager dependencies
- `Assets/SoftRobot/Editor/SoftRobotUrpSetup.cs` and the auto-generated demo scene target the **Universal Render Pipeline** (`com.unity.render-pipelines.universal`, tested at `17.5.0`). If you're dropping the package into a Built-in Render Pipeline project, delete `SoftRobotUrpSetup.cs` and `SoftRobotDemoSetup.cs` from the copied `Editor` folder to avoid pulling in the URP compile dependency — the `Runtime` scripts don't need it.

## Quick start

### Option A — open this project directly

1. Open the repo root in Unity Hub.
2. Let the editor finish importing. `SoftRobotDemoSetup` runs automatically on load and builds `Assets/Scenes/SoftRobotDemo.unity` with a robot, ground plane, directional light, and camera already wired up.
3. Press **Play** — the robot ping-pongs between two points via `SoftRobotPointToPointMover`.
4. Re-run the setup any time from **Soft Robot > Create or Open Demo Scene**, or repair the pipeline asset from **Soft Robot > Configure Universal Render Pipeline** if it's ever cleared.

### Option B — drop the package into an existing project

1. Copy `Assets/SoftRobot` into an existing Unity project's `Assets` folder (see [Requirements](#requirements) if you're not on URP).
2. Wait for Unity to compile the scripts.
3. Choose **GameObject > 3D Object > Soft Robot (Constant Curvature)**.
4. Select the new **Soft Robot** object and adjust `theta`/`phi` per section in the Inspector — the mesh rebuilds automatically.

Only need a static, non-moving model? Skip the scripts and drag `Assets/SoftRobot/Models/SoftRobot_DefaultPose.obj` directly into a scene.

See [`Assets/SoftRobot/README.md`](Assets/SoftRobot/README.md) for the full MATLAB-to-Unity parameter mapping, driving the robot from code, the point-to-point demo mover, and physics/RL integration notes.

## Regenerating the reference model

```bash
python3 generate_reference_obj.py
```

Rebuilds `Assets/SoftRobot/Models/SoftRobot_DefaultPose.obj` from the same procedural geometry used at runtime, useful when default pose angles or tube dimensions change.

## License

Licensed under the [GNU GPL v3.0](LICENSE).
