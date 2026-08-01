# Three-section soft robot for Unity

This asset recreates the supplied MATLAB `showRobot` geometry as a procedural Unity mesh. It contains three constant-curvature sections, two 3 mm spacer disks, and a distal sensor.

## Quick setup

1. Copy the `Assets/SoftRobot` folder into an existing Unity project.
2. Wait for Unity to compile the scripts.
3. Choose **GameObject > 3D Object > Soft Robot (Constant Curvature)**.
4. Select the new **Soft Robot** object and adjust `theta` and `phi` in the Inspector.
5. Assign materials if desired. If no material is assigned, Unity uses its default material.

The scripts use standard Unity APIs and do not require an external package. They are intended for Unity 2021.3 LTS or newer, including Unity 6.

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
