# jaomaisoftrobots

Unity package for simulating and driving a three-section constant-curvature soft robot, ported from a MATLAB `showRobot` reference model.

## Contents

```
Assets/SoftRobot/
├── Editor/SoftRobotMenu.cs              # GameObject > 3D Object > Soft Robot (Constant Curvature)
├── Runtime/ConstantCurvatureMesh.cs     # Procedural tube mesh generation
├── Runtime/SoftRobotConstantCurvature.cs # Component driving pose (theta/phi per section)
├── Models/SoftRobot_DefaultPose.obj(.mtl) # Pre-generated static reference pose
└── README.md                            # Full setup guide and MATLAB-to-Unity mapping

generate_reference_obj.py                # Regenerates the static reference OBJ/MTL
```

## Quick setup

1. Copy `Assets/SoftRobot` into an existing Unity project's `Assets` folder.
2. Wait for Unity to compile the scripts (Unity 2021.3 LTS or newer, including Unity 6).
3. Choose **GameObject > 3D Object > Soft Robot (Constant Curvature)**.
4. Select the new **Soft Robot** object and adjust `theta`/`phi` per section in the Inspector.

See [`Assets/SoftRobot/README.md`](Assets/SoftRobot/README.md) for the full MATLAB-to-Unity parameter mapping, driving the robot from code, and physics/RL integration notes.

## Regenerating the reference model

```bash
python3 generate_reference_obj.py
```

Rebuilds `Assets/SoftRobot/Models/SoftRobot_DefaultPose.obj` from the same procedural geometry used at runtime, useful when default pose angles or tube dimensions change.
