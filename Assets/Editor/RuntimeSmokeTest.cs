using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Castaway.EditorTools
{
    /// <summary>
    /// Batch-mode entry point for the play-mode smoke test. Opens MainScene and
    /// enters play mode; the actual checks run in RuntimeSmokeRunner (runtime
    /// assembly) because entering play mode triggers a domain reload that wipes
    /// static editor state.
    ///
    /// Unity.exe -batchmode -projectPath &lt;path&gt; -castawaySmoke
    ///   -executeMethod Castaway.EditorTools.RuntimeSmokeTest.Run
    /// </summary>
    public static class RuntimeSmokeTest
    {
        public static void Run()
        {
            if (!Application.isBatchMode)
            {
                Debug.LogWarning("[SMOKE] Run this test from the command line (-batchmode -castawaySmoke).");
                return;
            }
            EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity");
            EditorApplication.EnterPlaymode();
        }
    }
}
