using UnityEditor;
using UnityEngine;

namespace RealMethod.Editor
{
    [InitializeOnLoad]
    public class SceneHiterarchy
    {
        static bool Enable = false;
        static SceneHiterarchy()
        {
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGUI;
        }

        static void OnHierarchyItemGUI(int instanceID, Rect selectionRect)
        {
            if (!Enable)
                return;

            // Convert instanceID to actual GameObject
            GameObject go = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
            if (go == null) return;

            // ── 1. COLOR TINT entire row for inactive GameObjects ──────────────
            if (!go.activeSelf)
            {
                EditorGUI.DrawRect(selectionRect, new Color(1f, 0f, 0f, 0.08f));
            }

            // ── 2. ICON on the right side: show camera icon if has Camera ──────
            if (go.GetComponent<Camera>() != null)
            {
                Rect iconRect = new Rect(selectionRect.xMax - 18, selectionRect.y, 16, 16);
                GUIContent icon = EditorGUIUtility.IconContent("Camera Icon");
                GUI.Label(iconRect, icon);
            }

            // ── 3. ICON: show light bulb if has Light ──────────────────────────
            if (go.GetComponent<Light>() != null)
            {
                Rect iconRect = new Rect(selectionRect.xMax - 36, selectionRect.y, 16, 16);
                GUIContent icon = EditorGUIUtility.IconContent("Light Icon");
                GUI.Label(iconRect, icon);
            }

            // ── 4. CLICKABLE BUTTON: toggle active state on left side ──────────
            // Rect toggleRect = new Rect(selectionRect.xMin - 16, selectionRect.y, 16, 16);
            // bool newActive = GUI.Toggle(toggleRect, go.activeSelf, GUIContent.none);
            // if (newActive != go.activeSelf)
            // {
            //     Undo.RecordObject(go, "Toggle Active");
            //     go.SetActive(newActive);
            // }

            // ── 5. COLOR TAG: small colored square based on tag ────────────────
            Color tagColor = GetTagColor(go.tag);
            if (tagColor != Color.clear)
            {
                Rect tagRect = new Rect(selectionRect.xMax - 54, selectionRect.y + 2, 6, 12);
                EditorGUI.DrawRect(tagRect, tagColor);
            }

            // ── 6. LABEL: show layer name next to object name ─────────────────
            if (go.layer != 0) // not Default layer
            {
                GUIStyle labelStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    normal = { textColor = new Color(0.5f, 0.8f, 1f, 0.7f) },
                    alignment = TextAnchor.MiddleRight
                };

                Rect labelRect = new Rect(selectionRect.x, selectionRect.y,
                                          selectionRect.width - 60, selectionRect.height);
                GUI.Label(labelRect, LayerMask.LayerToName(go.layer), labelStyle);
            }
        }

        static Color GetTagColor(string tag)
        {
            return tag switch
            {
                "Player" => new Color(0f, 1f, 0f, 0.7f),
                "Enemy" => new Color(1f, 0f, 0f, 0.7f),
                "Respawn" => new Color(1f, 1f, 0f, 0.7f),
                "Finish" => new Color(0f, 0.5f, 1f, 0.7f),
                _ => Color.clear
            };
        }

    }
}