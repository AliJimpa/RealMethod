using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealMethod.Editor
{
    [InitializeOnLoad]
    public class CachPoseWindow : EditorWindow
    {
        private const string MenuItem = "Export/CachPose";
        private const string AssetMenuItem = "Assets/Export/CachPose";
        private const string ClassLabel = "ClassType";
        private string folderPath;
        private string assetName;
        private string[] displayNames;
        private string[] typeNames;
        private int currentIndex = 0;
        private GameObject SelectedObject => Selection.activeGameObject;
        private static UnityEngine.Object ClickedObject => Selection.activeObject;
        private static bool IsFromScene = true;


        // ContextMenuItem
        static CachPoseWindow()
        {
            SceneHierarchyHooks.addItemsToGameObjectContextMenu += OnAddContextMenuItems;
        }
        static void OnAddContextMenuItems(GenericMenu menu, GameObject go)
        {
            if (go != null)
            {
                // Add a separator before your items (optional)
                menu.AddSeparator("");

                // Add your custom item
                menu.AddItem(
                    new GUIContent(MenuItem),
                    false, // not checked
                    () => OpenWindowOnGameObject(go)
                );
            }

            // Example: disabled item
            // if (go.GetComponent<Rigidbody>() == null)
            // {
            //     menu.AddDisabledItem(new GUIContent("My Tools/Needs Rigidbody"));
            // }
            // else
            // {
            //     menu.AddItem(new GUIContent("My Tools/Reset Rigidbody"), false,
            //         () => TEST_ResetRigidbody(go));
            // }
        }
        static void OpenWindowOnGameObject(GameObject go)
        {
            IsFromScene = true;
            ShowWindow();
        }
        [MenuItem(AssetMenuItem, false, 2000)]
        private static void CreateFromPrefab()
        {
            IsFromScene = false;
            ShowWindow();
        }
        [MenuItem(AssetMenuItem, true)]
        private static bool ValidateCreateFromPrefab()
        {
            if (ClickedObject == null)
                return false;
            // Only show for prefab assets
            return PrefabUtility.GetPrefabAssetType(ClickedObject) != PrefabAssetType.NotAPrefab;
        }


        // Window
        public static void ShowWindow(Vector2 mousePos = default)
        {
            CachPoseWindow window = GetWindow<CachPoseWindow>(title: "CachePose Exporter", utility: true);
            window.minSize = new Vector2(300, 200);
            window.maxSize = new Vector2(300, 200);

            // Position near right-click location
            Vector2 screenPos = mousePos != default
                ? GUIUtility.GUIToScreenPoint(mousePos)
                : new Vector2(Screen.width / 2f, Screen.height / 2f);

            window.position = new Rect(screenPos.x + 10, screenPos.y + 10, 300, 200);
            window.Show();
        }
        private void OnEnable()
        {
            if (IsFromScene)
            {
                folderPath = GetCurrentSelectedFolder();
                assetName = $"{SelectedObject.name}_Pose";
            }
            else
            {
                folderPath = Path.GetDirectoryName(AssetDatabase.GetAssetPath(ClickedObject));
                assetName = $"{ClickedObject.name}_Pose";
            }

            var types = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(CachePoseAsset).IsAssignableFrom(t) && !t.IsAbstract)
                .OrderBy(t => t.Name)
                .ToArray();

            displayNames = types.Select(t => t.Name).ToArray();
            typeNames = types.Select(t => t.AssemblyQualifiedName).ToArray();
        }
        private void OnGUI()
        {
            if (!IsActive())
                return;

            EditorGUILayout.LabelField("Setting", EditorStyles.boldLabel);


            assetName = EditorGUILayout.TextField("Name: ", assetName);
            RenderClassList();
            folderPath = EditorGUILayout.TextField("Path: ", folderPath);

            GUILayout.Space(20);

            if (GUILayout.Button("Export"))
            {
                var asset = CreateScriptableAsset(GetSelectedClassType(), assetName);
                if (asset is ICacheAsset provider)
                {
                    if (IsFromScene)
                    {
                        provider.CachePoseByGameObject(SelectedObject);
                    }
                    else
                    {
                        provider.CachePoseByGameObject(ClickedObject);
                    }

                }
                CloseWindow();
            }
        }
        private bool IsActive()
        {
            return displayNames != null;
        }
        private string GetCurrentSelectedFolder()
        {
            ProjectSettingAsset Setting;
            if (RM_Editor.TryLoadProjectSettingAsset(out Setting))
            {
                return Setting.GetFolderAddressByType(ProjectSettingAsset.AssetFormat.ScriptableObject).GetFolderPath();
            }

            string path = "Assets";

            if (Selection.assetGUIDs.Length > 0)
            {
                path = AssetDatabase.GUIDToAssetPath(Selection.assetGUIDs[0]);

                // If selected item is a file, get its folder
                if (!AssetDatabase.IsValidFolder(path))
                {
                    path = System.IO.Path.GetDirectoryName(path);
                }
            }

            return path;
        }
        private ScriptableObject CreateScriptableAsset(Type ClassType, string assetName)
        {
            ScriptableObject asset = CreateInstance(ClassType);
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{assetName}.asset");
            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return asset;
        }
        private Type GetSelectedClassType()
        {
            string classTypeName = typeNames[currentIndex];
            Type type = Type.GetType(classTypeName);

            if (type == null)
            {
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    type = assembly.GetType(classTypeName);
                    if (type != null)
                        break;
                }
            }

            return type;
        }
        private T CreateScriptableAsset<T>(string folderPath, string assetName) where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();

            string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                $"{folderPath}/{assetName}.asset"
            );

            AssetDatabase.CreateAsset(asset, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            return asset;
        }
        private void RenderClassList()
        {
            if (displayNames.Length == 0)
            {
                EditorGUILayout.LabelField(ClassLabel, "No class found");
                return;
            }
            currentIndex = EditorGUILayout.Popup(ClassLabel, currentIndex, displayNames);
        }
        public void CloseWindow()
        {
            CachPoseWindow window = GetWindow<CachPoseWindow>();
            if (window != null)
            {
                window.Close();
            }
        }

    }


    public class PrefabContextMenu
    {

    }
}
