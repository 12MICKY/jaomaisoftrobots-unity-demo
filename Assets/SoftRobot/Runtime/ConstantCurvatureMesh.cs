using System.Collections.Generic;
using UnityEngine;

namespace SoftRobotUnity
{
    internal static class ConstantCurvatureMesh
    {
        private const float Epsilon = 0.000001f;

        // Single source of truth for the constant-curvature frame at parameter u in [0, 1]
        // along a section. GetEndPose (u = 1) and CreateTube's per-ring loop both call this
        // so the end caps / chained section-spacer positions can never drift out of sync with
        // the tube surface. generate_reference_obj.py re-implements this same formula in
        // Python (no shared build step exists) — keep both in sync if this changes.
        private static void EvaluateFrame(
            float length, float rho, float phi, Vector3 bendAxis, float u,
            out Vector3 center, out Quaternion frame)
        {
            float localRho = rho * u;
            frame = Mathf.Abs(rho) < Epsilon
                ? Quaternion.identity
                : Quaternion.AngleAxis(localRho * Mathf.Rad2Deg, bendAxis);

            if (Mathf.Abs(rho) < Epsilon)
            {
                center = Vector3.forward * (length * u);
            }
            else
            {
                float curvatureRadius = length / rho;
                center = new Vector3(
                    curvatureRadius * (1f - Mathf.Cos(localRho)) * Mathf.Cos(phi),
                    curvatureRadius * (1f - Mathf.Cos(localRho)) * Mathf.Sin(phi),
                    curvatureRadius * Mathf.Sin(localRho));
            }
        }

        public static void GetEndPose(
            float length,
            float thetaDegrees,
            float phiDegrees,
            out Vector3 endPosition,
            out Quaternion endRotation)
        {
            float rho = 2f * thetaDegrees * Mathf.Deg2Rad;
            float phi = phiDegrees * Mathf.Deg2Rad;
            Vector3 bendAxis = new Vector3(-Mathf.Sin(phi), Mathf.Cos(phi), 0f);
            EvaluateFrame(length, rho, phi, bendAxis, 1f, out endPosition, out endRotation);
        }

        public static Mesh CreateStraightTube(
            Mesh reuseMesh,
            float length,
            float radius,
            int longitudinalSubdivisions,
            int radialSubdivisions,
            bool capEnds,
            string meshName)
        {
            return CreateTube(
                reuseMesh,
                length,
                radius,
                0f,
                0f,
                longitudinalSubdivisions,
                radialSubdivisions,
                capEnds,
                meshName);
        }

        /// <param name="reuseMesh">
        /// An existing mesh to clear and refill in place, or null to allocate a new one.
        /// Callers should pass a mesh they already own (e.g. the previous frame's generated
        /// mesh) to avoid allocating a new Mesh object on every rebuild.
        /// </param>
        public static Mesh CreateTube(
            Mesh reuseMesh,
            float length,
            float radius,
            float thetaDegrees,
            float phiDegrees,
            int longitudinalSubdivisions,
            int radialSubdivisions,
            bool capEnds,
            string meshName)
        {
            longitudinalSubdivisions = Mathf.Max(1, longitudinalSubdivisions);
            radialSubdivisions = Mathf.Max(3, radialSubdivisions);

            float rho = 2f * thetaDegrees * Mathf.Deg2Rad;
            float phi = phiDegrees * Mathf.Deg2Rad;
            Vector3 bendAxis = new Vector3(-Mathf.Sin(phi), Mathf.Cos(phi), 0f);

            int ringStride = radialSubdivisions + 1;
            var vertices = new List<Vector3>((longitudinalSubdivisions + 1) * ringStride);
            var normals = new List<Vector3>(vertices.Capacity);
            var uvs = new List<Vector2>(vertices.Capacity);
            var triangles = new List<int>(longitudinalSubdivisions * radialSubdivisions * 6);

            for (int i = 0; i <= longitudinalSubdivisions; i++)
            {
                float u = i / (float)longitudinalSubdivisions;
                EvaluateFrame(length, rho, phi, bendAxis, u, out Vector3 center, out Quaternion frame);

                Vector3 ringX = frame * Vector3.right;
                Vector3 ringY = frame * Vector3.up;

                for (int j = 0; j <= radialSubdivisions; j++)
                {
                    float v = j / (float)radialSubdivisions;
                    float angle = v * Mathf.PI * 2f;
                    Vector3 normal = ringX * Mathf.Cos(angle) + ringY * Mathf.Sin(angle);
                    vertices.Add(center + normal * radius);
                    normals.Add(normal.normalized);
                    uvs.Add(new Vector2(v, u));
                }
            }

            for (int i = 0; i < longitudinalSubdivisions; i++)
            {
                for (int j = 0; j < radialSubdivisions; j++)
                {
                    int a = i * ringStride + j;
                    int b = a + ringStride;
                    int c = b + 1;
                    int d = a + 1;
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(c);
                    triangles.Add(a);
                    triangles.Add(c);
                    triangles.Add(d);
                }
            }

            if (capEnds)
            {
                AddCap(vertices, normals, uvs, triangles, Vector3.zero, Quaternion.identity, radius,
                    radialSubdivisions, false);

                GetEndPose(length, thetaDegrees, phiDegrees, out Vector3 endPosition, out Quaternion endRotation);
                AddCap(vertices, normals, uvs, triangles, endPosition, endRotation, radius,
                    radialSubdivisions, true);
            }

            Mesh mesh = reuseMesh != null ? reuseMesh : new Mesh();
            mesh.Clear();
            mesh.name = meshName;
            if (vertices.Count > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0, true);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddCap(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles,
            Vector3 center,
            Quaternion frame,
            float radius,
            int radialSubdivisions,
            bool forward)
        {
            Vector3 capNormal = frame * (forward ? Vector3.forward : Vector3.back);
            Vector3 ringX = frame * Vector3.right;
            Vector3 ringY = frame * Vector3.up;
            int centerIndex = vertices.Count;
            vertices.Add(center);
            normals.Add(capNormal);
            uvs.Add(new Vector2(0.5f, 0.5f));

            int ringStart = vertices.Count;
            for (int j = 0; j <= radialSubdivisions; j++)
            {
                float v = j / (float)radialSubdivisions;
                float angle = v * Mathf.PI * 2f;
                Vector3 radial = ringX * Mathf.Cos(angle) + ringY * Mathf.Sin(angle);
                vertices.Add(center + radial * radius);
                normals.Add(capNormal);
                uvs.Add(new Vector2(0.5f + 0.5f * Mathf.Cos(angle), 0.5f + 0.5f * Mathf.Sin(angle)));
            }

            for (int j = 0; j < radialSubdivisions; j++)
            {
                if (forward)
                {
                    triangles.Add(centerIndex);
                    triangles.Add(ringStart + j);
                    triangles.Add(ringStart + j + 1);
                }
                else
                {
                    triangles.Add(centerIndex);
                    triangles.Add(ringStart + j + 1);
                    triangles.Add(ringStart + j);
                }
            }
        }
    }
}
