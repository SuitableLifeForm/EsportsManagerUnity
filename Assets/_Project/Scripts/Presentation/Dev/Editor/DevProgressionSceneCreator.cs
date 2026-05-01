using EsportsManager.Presentation.Dev;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EsportsManager.Presentation.Dev.Editor
{
    public static class DevProgressionSceneCreator
    {
        private const string ScenePath = "Assets/Scenes/DevProgressionScreen.unity";

        [MenuItem("Tools/EsportsManager/Create Dev Progression Scene")]
        public static void CreateDevProgressionScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var root = new GameObject("DevProgressionScreen");
            _ = root.AddComponent<DevProgressionScreen>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Selection.activeObject = root;
        }
    }
}

