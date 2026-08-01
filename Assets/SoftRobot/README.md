# Three-section soft robot for Unity

This asset recreates the supplied MATLAB `showRobot` geometry as a procedural Unity mesh. It contains three constant-curvature sections, two 3 mm spacer disks, and a distal sensor.

## Quick setup

1. Copy the `Assets/SoftRobot` folder into an existing Unity project.
2. Wait for Unity to compile the scripts.
3. Choose **GameObject > 3D Object > Soft Robot (Constant Curvature)**.
4. Select the new **Soft Robot** object and adjust `theta` and `phi` in the Inspector.
5. Assign materials if desired. If no material is assigned, Unity uses its default material.

The `Runtime` scripts use standard Unity APIs and do not require an external package. They are intended for Unity 2021.3 LTS or newer (developed on Unity 6000.5.6f1). `SoftRobotUrpSetup.cs` and `SoftRobotDemoSetup.cs` in `Editor` reference the Universal Render Pipeline — drop them if your target project uses the Built-in Render Pipeline instead.

## Editor menu items

| Menu item | Effect |
|---|---|
| **GameObject > 3D Object > Soft Robot (Constant Curvature)** | Adds a `SoftRobotConstantCurvature` object to the current scene at the selection |
| **Soft Robot > Create or Open Demo Scene** | Builds (or reopens and refreshes) `Assets/Scenes/SoftRobotDemo.unity` — a robot, ground plane, light, and camera fully wired for Play mode |
| **Soft Robot > Configure Universal Render Pipeline** | Creates/repairs the URP pipeline and renderer assets under `Assets/Settings` and assigns them as the project's default pipeline |

`SoftRobotDemoSetup` also runs automatically via `[InitializeOnLoadMethod]` the first time the editor loads the project, so the demo scene exists without any manual steps.

## Point-to-point demo motion

`SoftRobotPointToPointMover` (in `Runtime`) moves the GameObject it's attached to smoothly between `pointA` and `pointB` in world space — it's what animates the robot in the auto-generated demo scene.

| Field | Purpose |
|---|---|
| `pointA` / `pointB` | Endpoints of the travel path (world space) |
| `speedMetresPerSecond` | Travel speed along the path |
| `pingPong` | Loop back and forth instead of stopping at `pointB` |
| `smoothMotion` | Ease in/out (smoothstep) instead of linear interpolation |
| `faceTravelDirection` | Yaw the object to face its direction of travel |

It only moves the transform — combine it with `SoftRobotConstantCurvature.SetPose` if you also want the bend pose to change during the traversal.

## MATLAB-to-Unity mapping

| MATLAB value | Unity field | Interpretation |
|---|---|---|
| `robot_params.L` | `Section Length Mm` | Arc length of each of the three sections |
| `radius = 5.5` | `Robot Radius Mm` | Tube radius |
| `thetap2(i) = xi_i` | `Section i > Theta Degrees` | Half of the total bending angle |
| `phip2(i)` | `Section i > Phi Degrees` | Bending-plane direction measured from local +X |
| `rho_i = 2*xi_i` | calculated internally | Total constant-curvature bending angle |
| `T_disk = transxyz(0,0,3)` | `Spacer Length Mm = 3` | Axial distance between sections |
| `sensor_L` | `Sensor Length Mm` | Distal straight sensor length |
| `T_home2` | parent GameObject transform | Set position and rotation on the Soft Robot GameObject |

The model keeps the MATLAB coordinate convention inside the robot object: MATLAB X/Y/Z map to Unity local X/Y/Z. The undeformed robot therefore points along Unity local +Z. Rotate the parent GameObject if your scene uses +Y as the anatomical longitudinal axis.

## Driving the robot from code

```csharp
using SoftRobotUnity;
using UnityEngine;

public class RobotDriver : MonoBehaviour
{
    public SoftRobotConstantCurvature robot;

    void Update()
    {
        robot.SetPose(
            15f, 0f,    // theta1, phi1
           -10f, 90f,   // theta2, phi2
            20f, -45f); // theta3, phi3

        Vector3 tipPosition = robot.TipWorldPosition;
        Quaternion tipRotation = robot.TipWorldRotation;
    }
}
```

For an RL action array:

```csharp
robot.SetPose(
    new float[] { theta1, theta2, theta3 },
    new float[] { phi1, phi2, phi3 });
```

`TipFrame` provides a transform that can hold a camera, distance sensor, or target marker. `TipWorldPosition` is suitable for observations and goal-distance rewards.

## Physics and RL notes

- Turn on `Generate Mesh Colliders` only if exact curved-surface collision is necessary. Re-cooking MeshColliders at every action step is relatively expensive.
- For faster training, leave that option off and add a small chain of capsule colliders, or evaluate collision against the sampled centreline mathematically.
- `SetPose` rebuilds the visible surface immediately. If your policy runs at a very high control frequency, update the pose at the physics/control rate rather than every rendered frame.
- The model is kinematic. It reproduces the constant-curvature shape but does not simulate pneumatic pressure, material deformation, hysteresis, or fluid-structure interaction.

## Included static model

`Models/SoftRobot_DefaultPose.obj` is a pre-generated reference pose using theta `[15, -10, 20]` degrees and phi `[0, 90, -45]` degrees. Drag it into a scene if you only need a fixed mesh. Use the procedural component when the robot must move.

<p align="center">
  <img src="../../docs/images/soft_robot_reference_pose.png" alt="Rendered preview of the default three-section soft robot pose" width="320">
</p>
