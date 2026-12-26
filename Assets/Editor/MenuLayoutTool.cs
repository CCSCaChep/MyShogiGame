/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shogi.EditorTools
{
    /// <summary>
    /// Công cụ Editor tự động chuẩn hóa kích thước, vị trí và trạng thái ẩn/hiện các panel phụ trong MenuScene.
    /// </summary>
    public static class MenuLayoutTool
    {
        private static readonly string[] ModalNames =
        {
            "SettingPanel", "SettingsPanel",
            "AchievementPanel",
            "ExtralPanel", "ExtraPanel",
            "AboutUsPanel"
        };

        [MenuItem("Tools/Shogi UI/Arrange Menu Modals")]
        public static void ArrangeMenuModals()
        {
            Scene scene = SceneManager.GetActiveScene();
            int count = 0;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "ModalBackdrop")
                    {
                        Undo.RecordObject(t.gameObject, "Hide ModalBackdrop");
                        t.gameObject.SetActive(false);
                        count++;
                        continue;
                    }

                    foreach (string modalName in ModalNames)
                    {
                        if (t.name != modalName) continue;
                        var rt = t.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            Undo.RecordObject(rt, "Arrange Menu Modal");
                            rt.anchorMin = new Vector2(0.5f, 0.5f);
                            rt.anchorMax = new Vector2(0.5f, 0.5f);
                            rt.pivot = new Vector2(0.5f, 0.5f);
                            rt.anchoredPosition = Vector2.zero;
                            rt.sizeDelta = new Vector2(256f, 192f);
                        }
                        Undo.RecordObject(t.gameObject, "Hide Menu Modal");
                        t.gameObject.SetActive(false);
                        count++;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[MenuLayoutTool] Đã căn chuẩn 256x192 và ẩn mặc định {count} panel phụ trong {scene.name}.");
        }
    }
}
#endif