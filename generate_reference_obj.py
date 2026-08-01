#!/usr/bin/env python3
"""Generate the static OBJ reference pose included with the Unity asset.

The curve math in Obj.tube() below is a hand-ported copy of
ConstantCurvatureMesh.EvaluateFrame in
Assets/SoftRobot/Runtime/ConstantCurvatureMesh.cs. There is no shared build
step between Python and C#, so if that formula ever changes, update both or
this reference model will silently drift from the live Unity mesh.
"""

from math import cos, pi, sin
from pathlib import Path


OUT = Path(__file__).parent / "Assets" / "SoftRobot" / "Models" / "SoftRobot_DefaultPose.obj"
MTL = "SoftRobot_DefaultPose.mtl"
SCALE = 0.001
LENGTH = 40.0 * SCALE
RADIUS = 5.5 * SCALE
SPACER_LENGTH = 3.0 * SCALE
SPACER_RADIUS = 6.5 * SCALE
SENSOR_LENGTH = 15.0 * SCALE
SENSOR_RADIUS = 3.5 * SCALE
POSES = [(15.0, 0.0), (-10.0, 90.0), (20.0, -45.0)]
LONGITUDINAL = 24
RADIAL = 18


def add(a, b):
    return tuple(x + y for x, y in zip(a, b))


def mul(m, v):
    return tuple(sum(m[r][c] * v[c] for c in range(3)) for r in range(3))


def matmul(a, b):
    return tuple(tuple(sum(a[r][k] * b[k][c] for k in range(3)) for c in range(3)) for r in range(3))


def axis_angle(axis, angle):
    x, y, z = axis
    c, s, t = cos(angle), sin(angle), 1.0 - cos(angle)
    return (
        (t*x*x+c, t*x*y-s*z, t*x*z+s*y),
        (t*x*y+s*z, t*y*y+c, t*y*z-s*x),
        (t*x*z-s*y, t*y*z+s*x, t*z*z+c),
    )


IDENTITY = ((1.0, 0.0, 0.0), (0.0, 1.0, 0.0), (0.0, 0.0, 1.0))


class Obj:
    def __init__(self):
        self.lines = [f"mtllib {MTL}"]
        self.vertex_count = 0

    def tube(self, name, length, radius, theta, phi_deg, position, rotation, material):
        self.lines += [f"o {name}", f"usemtl {material}"]
        rho = 2.0 * theta * pi / 180.0
        phi = phi_deg * pi / 180.0
        axis = (-sin(phi), cos(phi), 0.0)
        base = self.vertex_count

        for i in range(LONGITUDINAL + 1):
            u = i / LONGITUDINAL
            angle = rho * u
            frame = IDENTITY if abs(rho) < 1e-9 else axis_angle(axis, angle)
            if abs(rho) < 1e-9:
                center = (0.0, 0.0, length * u)
            else:
                curve_radius = length / rho
                center = (
                    curve_radius * (1.0 - cos(angle)) * cos(phi),
                    curve_radius * (1.0 - cos(angle)) * sin(phi),
                    curve_radius * sin(angle),
                )
            for j in range(RADIAL):
                a = 2.0 * pi * j / RADIAL
                radial = mul(frame, (cos(a) * radius, sin(a) * radius, 0.0))
                world = add(position, mul(rotation, add(center, radial)))
                self.lines.append("v {:.9f} {:.9f} {:.9f}".format(*world))
                normal = mul(rotation, mul(frame, (cos(a), sin(a), 0.0)))
                self.lines.append("vn {:.9f} {:.9f} {:.9f}".format(*normal))
                self.vertex_count += 1

        for i in range(LONGITUDINAL):
            for j in range(RADIAL):
                a = base + i * RADIAL + j + 1
                b = base + (i + 1) * RADIAL + j + 1
                c = base + (i + 1) * RADIAL + (j + 1) % RADIAL + 1
                d = base + i * RADIAL + (j + 1) % RADIAL + 1
                self.lines.append(f"f {a}//{a} {b}//{b} {c}//{c}")
                self.lines.append(f"f {a}//{a} {c}//{c} {d}//{d}")

        if abs(rho) < 1e-9:
            end = (0.0, 0.0, length)
            end_rotation = IDENTITY
        else:
            curve_radius = length / rho
            end = (
                curve_radius * (1.0 - cos(rho)) * cos(phi),
                curve_radius * (1.0 - cos(rho)) * sin(phi),
                curve_radius * sin(rho),
            )
            end_rotation = axis_angle(axis, rho)
        return add(position, mul(rotation, end)), matmul(rotation, end_rotation)


def main():
    obj = Obj()
    position, rotation = (0.0, 0.0, 0.0), IDENTITY
    materials = ["SectionRed", "SectionMagenta", "SectionBlue"]
    for i, ((theta, phi), material) in enumerate(zip(POSES, materials), 1):
        position, rotation = obj.tube(
            f"Section_{i}", LENGTH, RADIUS, theta, phi, position, rotation, material)
        if i < 3:
            position, rotation = obj.tube(
                f"Spacer_{i}", SPACER_LENGTH, SPACER_RADIUS, 0.0, 0.0,
                position, rotation, "SpacerBlack")
    obj.tube("Sensor", SENSOR_LENGTH, SENSOR_RADIUS, 0.0, 0.0, position, rotation, "SensorSilver")
    OUT.write_text("\n".join(obj.lines) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
