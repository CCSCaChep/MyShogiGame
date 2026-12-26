/****************/
// 202418929
// Hoàng Chí Kiệt
/****************/

#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace Shogi.EditorTools
{
    /// <summary>
    /// Công cụ Editor hỗ trợ xuất thông số tọa độ và tự động căn chỉnh bố cục PreGamePanel.
    /// </summary>
    public static class PreGameLayoutTool
    {
        private const string PanelName = "Pregame Pannel";
        private const string MenuDump = "Tools/Shogi UI/Dump PreGame Layout";
        private const string MenuArrange = "Tools/Shogi UI/Auto Arrange PreGame Layout";

        [MenuItem(MenuDump)]
        public static void DumpPreGameLayout()
        {
            GameObject panel = FindPreGamePanel();
            if (panel == null) return;

            var sb = new StringBuilder();
            sb.AppendLine($"=== LAYOUT DUMP: {panel.name} ===");

            RectTransform[] rects = panel.GetComponentsInChildren<RectTransform>(true);
            foreach (RectTransform rt in rects)
            {
                if (rt.gameObject == panel) continue;
                var tmp = rt.GetComponent<TMP_Text>();
                string txt = tmp != null ? $" | Text=\"{tmp.text}\" (Size={tmp.fontSize})" : "";
                sb.AppendLine(
                    $"- {rt.name} (Parent: {rt.parent.name}): " +
                    $"Pos=({rt.anchoredPosition.x:F1}, {rt.anchoredPosition.y:F1}), " +
                    $"Size=({rt.sizeDelta.x:F1} x {rt.sizeDelta.y:F1}){txt}");
            }

            Debug.Log(sb.ToString());
        }

        [MenuItem(MenuArrange)]
        public static void AutoArrangePreGameLayout()
        {
            GameObject panel = FindPreGamePanel();
            if (panel == null) return;

            Undo.RegisterFullObjectHierarchyUndo(panel, "Auto Arrange PreGame Layout");

            SetRect(panel, "SideLable",       new Vector2(0f, 44f),   new Vector2(76f, 12f), "Choose side", 6.5f);
            SetRect(panel, "SideLabel",       new Vector2(0f, 44f),   new Vector2(76f, 12f), "Choose side", 6.5f);

            SetRect(panel, "SideSente",       new Vector2(-26f, 26f), new Vector2(24f, 18f));
            SetRect(panel, "SideGote",        new Vector2(0f, 26f),   new Vector2(24f, 18f));
            SetRect(panel, "SideRandom",      new Vector2(26f, 26f),  new Vector2(24f, 18f));

            SetRect(panel, "BotLable",        new Vector2(0f, 6f),    new Vector2(76f, 12f), "Bot Difficulty", 6.5f);
            SetRect(panel, "BotLabel",        new Vector2(0f, 6f),    new Vector2(76f, 12f), "Bot Difficulty", 6.5f);

            SetRect(panel, "DifficultyDropdown", new Vector2(0f, -12f), new Vector2(76f, 18f));
            SetRect(panel, "StartGameButton",    new Vector2(0f, -38f), new Vector2(76f, 20f));

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[PreGameLayoutTool] Đã căn chỉnh lại bố cục Pregame Pannel (có thể bấm Cmd+Z để hoàn tác).");
        }

        private static GameObject FindPreGamePanel()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == PanelName || t.name == "PreGamePanel")
                        return t.gameObject;
                }
            }
            Debug.LogWarning($"[PreGameLayoutTool] Không tìm thấy '{PanelName}' trong Scene hiện tại.");
            return null;
        }

        private static void SetRect(GameObject panel, string childName, Vector2 pos, Vector2 size, string labelText = null, float fontSize = -1f)
        {
            foreach (Transform t in panel.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != childName) continue;
                var rt = t.GetComponent<RectTransform>();
                if (rt == null) return;

                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;

                if (labelText != null)
                {
                    var tmp = t.GetComponent<TMP_Text>();
                    if (tmp != null)
                    {
                        tmp.text = labelText;
                        if (fontSize > 0f) tmp.fontSize = fontSize;
                        tmp.alignment = TextAlignmentOptions.Center;
                    }
                }
                return;
            }
        }
    }
}
#endif