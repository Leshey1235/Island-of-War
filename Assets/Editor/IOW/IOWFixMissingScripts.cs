using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IslandOfWar.EditorTools
{
    /// <summary>Удаляет с объектов открытых сцен компоненты с потерянными скриптами ("Script is missing").</summary>
    public static class IOWFixMissingScripts
    {
        [MenuItem("Tools/Island of War/0. Remove Missing Scripts (open scenes)")]
        public static void Run()
        {
            int removed = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene sc = SceneManager.GetSceneAt(i);
                if (!sc.isLoaded) continue;
                int inScene = 0;
                foreach (GameObject root in sc.GetRootGameObjects())
                    inScene += Clean(root);
                if (inScene > 0) EditorSceneManager.MarkSceneDirty(sc);
                removed += inScene;
            }
            Debug.Log("[IOW] Удалено компонентов с потерянными скриптами: " + removed + ". Сохраните сцену (Ctrl+S).");
        }

        static int Clean(GameObject go)
        {
            int n = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            foreach (Transform child in go.transform)
                n += Clean(child.gameObject);
            return n;
        }
    }
}
