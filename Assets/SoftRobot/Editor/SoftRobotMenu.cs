#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SoftRobotUnity.Editor
{
    public static class SoftRobotMenu
    {
        [MenuItem("GameObject/3D Object/Soft Robot (Constant Curvature)", false, 20)]
        private static void CreateSoftRobot(MenuCommand menuCommand)
        {
            GameObject robotObject = new GameObject("Soft Robot");
            GameObjectUtility.SetParentAndAlign(robotObject, menuCommand.context as GameObject);
            Undo.RegisterCreatedObjectUndo(robotObject, "Create Soft Robot");

            SoftRobotConstantCurvature robot = Undo.AddComponent<SoftRobotConstantCurvature>(robotObject);
            robot.RebuildRobot();
            Selection.activeGameObject = robotObject;
        }
    }
}
#endif
