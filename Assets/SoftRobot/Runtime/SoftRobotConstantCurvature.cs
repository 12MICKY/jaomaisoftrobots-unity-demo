using System;
using UnityEngine;

namespace SoftRobotUnity
{
    /// <summary>
    /// Procedural three-section constant-curvature robot based on the supplied
    /// MATLAB showRobot function. MATLAB Z is kept as Unity local Z.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class SoftRobotConstantCurvature : MonoBehaviour
    {
        [Serializable]
        public struct SectionPose
        {
            [Tooltip("MATLAB theta/xi in degrees. The actual section bend is rho = 2 * theta.")]
            [Range(-85f, 85f)] public float thetaDegrees;

            [Tooltip("Bending-plane angle phi in degrees, measured in the local XY plane from +X.")]
            [Range(-180f, 180f)] public float phiDegrees;

            public SectionPose(float thetaDegrees, float phiDegrees)
            {
                this.thetaDegrees = thetaDegrees;
                this.phiDegrees = phiDegrees;
            }
        }

        [Header("Geometry from MATLAB (millimetres)")]
        [Min(0.1f)] public float sectionLengthMm = 40f;
        [Min(0.1f)] public float robotRadiusMm = 5.5f;
        [Min(0f)] public float spacerLengthMm = 3f;
        [Min(0.1f)] public float spacerRadiusMm = 6.5f;
        [Min(0f)] public float sensorLengthMm = 15f;
        [Min(0.1f)] public float sensorRadiusMm = 3.5f;

        [Tooltip("Unity units per millimetre. 0.001 makes 1 Unity unit equal 1 metre.")]
        [Min(0.000001f)] public float unityUnitsPerMm = 0.001f;

        [Header("Section pose")]
        public SectionPose section1 = new SectionPose(15f, 0f);
        public SectionPose section2 = new SectionPose(-10f, 90f);
        public SectionPose section3 = new SectionPose(20f, -45f);

        [Header("Mesh quality")]
        [Range(3, 128)] public int longitudinalSubdivisions = 24;
        [Range(3, 64)] public int radialSubdivisions = 18;
        public bool capTubeEnds = true;
        public bool generateMeshColliders;

        [Header("Optional materials")]
        public Material section1Material;
        public Material section2Material;
        public Material section3Material;
        public Material spacerMaterial;
        public Material sensorMaterial;

        private const string GeneratedRootName = "Generated Soft Robot";
        private static readonly string[] SectionNames = { "Section 1", "Section 2", "Section 3" };
        private static readonly string[] SpacerNames = { "Spacer 1", "Spacer 2" };

        [SerializeField, HideInInspector] private Transform generatedRoot;
        [SerializeField, HideInInspector] private Transform tipFrame;
        [SerializeField, HideInInspector] private Vector3 tipLocalPosition;
        [SerializeField, HideInInspector] private Quaternion tipLocalRotation = Quaternion.identity;

        public Vector3 TipLocalPosition => tipLocalPosition;
        public Quaternion TipLocalRotation => tipLocalRotation;
        public Vector3 TipWorldPosition => transform.TransformPoint(tipLocalPosition);
        public Quaternion TipWorldRotation => transform.rotation * tipLocalRotation;
        public Transform TipFrame => tipFrame;

        private void OnEnable()
        {
            RebuildRobot();
        }

        private void OnValidate()
        {
            sectionLengthMm = Mathf.Max(0.1f, sectionLengthMm);
            robotRadiusMm = Mathf.Max(0.1f, robotRadiusMm);
            spacerLengthMm = Mathf.Max(0f, spacerLengthMm);
            spacerRadiusMm = Mathf.Max(0.1f, spacerRadiusMm);
            sensorLengthMm = Mathf.Max(0f, sensorLengthMm);
            sensorRadiusMm = Mathf.Max(0.1f, sensorRadiusMm);
            unityUnitsPerMm = Mathf.Max(0.000001f, unityUnitsPerMm);
            longitudinalSubdivisions = Mathf.Max(3, longitudinalSubdivisions);
            radialSubdivisions = Mathf.Max(3, radialSubdivisions);
            RebuildRobot();
        }

        /// <summary>Set all MATLAB theta/xi and phi values, in degrees.</summary>
        public void SetPose(
            float theta1, float phi1,
            float theta2, float phi2,
            float theta3, float phi3)
        {
            section1.thetaDegrees = theta1;
            section1.phiDegrees = phi1;
            section2.thetaDegrees = theta2;
            section2.phiDegrees = phi2;
            section3.thetaDegrees = theta3;
            section3.phiDegrees = phi3;
            RebuildRobot();
        }

        /// <summary>Array API intended for an RL action or MATLAB bridge.</summary>
        public void SetPose(float[] thetaDegrees, float[] phiDegrees)
        {
            if (thetaDegrees == null || phiDegrees == null ||
                thetaDegrees.Length < 3 || phiDegrees.Length < 3)
            {
                throw new ArgumentException("thetaDegrees and phiDegrees must each contain three values.");
            }

            SetPose(
                thetaDegrees[0], phiDegrees[0],
                thetaDegrees[1], phiDegrees[1],
                thetaDegrees[2], phiDegrees[2]);
        }

        [ContextMenu("Rebuild Robot")]
        public void RebuildRobot()
        {
            EnsureGeneratedRoot();
            if (generatedRoot == null)
                return;

            float length = sectionLengthMm * unityUnitsPerMm;
            float radius = robotRadiusMm * unityUnitsPerMm;
            float spacerLength = spacerLengthMm * unityUnitsPerMm;
            float spacerRadius = spacerRadiusMm * unityUnitsPerMm;
            float sensorLength = sensorLengthMm * unityUnitsPerMm;
            float sensorRadius = sensorRadiusMm * unityUnitsPerMm;

            SectionPose[] poses = { section1, section2, section3 };
            Material[] materials = { section1Material, section2Material, section3Material };

            Vector3 chainPosition = Vector3.zero;
            Quaternion chainRotation = Quaternion.identity;

            for (int i = 0; i < 3; i++)
            {
                GameObject sectionObject = GetOrCreateChild(SectionNames[i]);
                sectionObject.transform.localPosition = chainPosition;
                sectionObject.transform.localRotation = chainRotation;
                sectionObject.transform.localScale = Vector3.one;

                string sectionMeshName = SectionNames[i] + " Mesh";
                Mesh sectionMesh = ConstantCurvatureMesh.CreateTube(
                    GetReusableMesh(sectionObject, sectionMeshName),
                    length,
                    radius,
                    poses[i].thetaDegrees,
                    poses[i].phiDegrees,
                    longitudinalSubdivisions,
                    radialSubdivisions,
                    capTubeEnds,
                    sectionMeshName);
                AssignMesh(sectionObject, sectionMesh, materials[i], generateMeshColliders);

                ConstantCurvatureMesh.GetEndPose(
                    length,
                    poses[i].thetaDegrees,
                    poses[i].phiDegrees,
                    out Vector3 sectionEnd,
                    out Quaternion sectionEndRotation);

                chainPosition += chainRotation * sectionEnd;
                chainRotation *= sectionEndRotation;

                if (i < 2)
                {
                    GameObject spacerObject = GetOrCreateChild(SpacerNames[i]);
                    spacerObject.transform.localPosition = chainPosition;
                    spacerObject.transform.localRotation = chainRotation;
                    spacerObject.transform.localScale = Vector3.one;

                    string spacerMeshName = SpacerNames[i] + " Mesh";
                    Mesh spacerMesh = ConstantCurvatureMesh.CreateStraightTube(
                        GetReusableMesh(spacerObject, spacerMeshName),
                        spacerLength,
                        spacerRadius,
                        Mathf.Max(1, longitudinalSubdivisions / 6),
                        radialSubdivisions,
                        true,
                        spacerMeshName);
                    AssignMesh(spacerObject, spacerMesh, spacerMaterial, generateMeshColliders);

                    chainPosition += chainRotation * Vector3.forward * spacerLength;
                }
            }

            GameObject sensorObject = GetOrCreateChild("Sensor");
            sensorObject.transform.localPosition = chainPosition;
            sensorObject.transform.localRotation = chainRotation;
            sensorObject.transform.localScale = Vector3.one;
            Mesh sensorMesh = ConstantCurvatureMesh.CreateStraightTube(
                GetReusableMesh(sensorObject, "Sensor Mesh"),
                sensorLength,
                sensorRadius,
                Mathf.Max(1, longitudinalSubdivisions / 4),
                radialSubdivisions,
                true,
                "Sensor Mesh");
            AssignMesh(sensorObject, sensorMesh, sensorMaterial, generateMeshColliders);

            tipLocalPosition = chainPosition + chainRotation * Vector3.forward * sensorLength;
            tipLocalRotation = chainRotation;

            GameObject tipObject = GetOrCreateChild("Tip Frame");
            tipFrame = tipObject.transform;
            tipFrame.localPosition = tipLocalPosition;
            tipFrame.localRotation = tipLocalRotation;
            tipFrame.localScale = Vector3.one;
        }

        private void EnsureGeneratedRoot()
        {
            if (generatedRoot != null && generatedRoot.parent == transform)
                return;

            Transform existing = transform.Find(GeneratedRootName);
            if (existing != null)
            {
                generatedRoot = existing;
                return;
            }

            GameObject rootObject = new GameObject(GeneratedRootName);
            generatedRoot = rootObject.transform;
            generatedRoot.SetParent(transform, false);
        }

        private GameObject GetOrCreateChild(string childName)
        {
            Transform child = generatedRoot.Find(childName);
            if (child != null)
                return child.gameObject;

            GameObject childObject = new GameObject(childName);
            childObject.transform.SetParent(generatedRoot, false);
            return childObject;
        }

        /// <summary>
        /// Returns the child's current mesh if it looks like one we generated previously
        /// (same expected name), so the caller can refill it in place instead of allocating
        /// a new Mesh object every rebuild. Returns null otherwise.
        /// </summary>
        private static Mesh GetReusableMesh(GameObject target, string expectedMeshName)
        {
            Mesh mesh = target.GetComponent<MeshFilter>()?.sharedMesh;
            return mesh != null && mesh.name == expectedMeshName ? mesh : null;
        }

        private static void AssignMesh(GameObject target, Mesh mesh, Material material, bool addCollider)
        {
            MeshFilter filter = target.GetComponent<MeshFilter>();
            if (filter == null)
                filter = target.AddComponent<MeshFilter>();

            if (filter.sharedMesh != mesh)
            {
                DestroyGeneratedMesh(filter.sharedMesh);
                filter.sharedMesh = mesh;
            }

            MeshRenderer renderer = target.GetComponent<MeshRenderer>();
            if (renderer == null)
                renderer = target.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            MeshCollider collider = target.GetComponent<MeshCollider>();
            if (addCollider)
            {
                if (collider == null)
                    collider = target.AddComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
            else if (collider != null)
            {
                if (Application.isPlaying)
                    Destroy(collider);
                else
                    DestroyImmediate(collider);
            }
        }

        private static void DestroyGeneratedMesh(Mesh mesh)
        {
            if (mesh == null || !mesh.name.EndsWith(" Mesh", StringComparison.Ordinal))
                return;

#if UNITY_EDITOR
            // Never delete a real, saved project asset — only meshes we created at runtime,
            // even if a user-authored asset happens to share our " Mesh" naming convention.
            if (UnityEditor.EditorUtility.IsPersistent(mesh))
                return;
#endif

            if (Application.isPlaying)
                Destroy(mesh);
            else
                DestroyImmediate(mesh);
        }
    }
}
