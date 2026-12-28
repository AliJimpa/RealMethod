using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RealMethod.Editor
{
    [CustomEditor(typeof(TerrainCollider), true)]
    public class TerrainEditor : UnityEditor.Editor
    {
        private UnityEditor.Editor builtInEditor;
        private int[] treeCounts;
        private int totalTrees;
        private TerrainCollider collider;

        private void OnEnable()
        {
            collider = (TerrainCollider)target;
        }

        private void OnDisable()
        {
            if (builtInEditor != null) DestroyImmediate(builtInEditor);
        }

        public override void OnInspectorGUI()
        {
            DrawUnityInspector();

            TerrainData data = collider.terrainData;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Terrain Tools", EditorStyles.boldLabel);
            if (data == null)
            {
                EditorGUILayout.HelpBox("No TerrainData assigned.", MessageType.Info);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Refresh"))
            {
                treeCounts = CountTrees(data);
                totalTrees = data.treeInstanceCount;
            }
            EditorGUILayout.LabelField($"🌲 Total: {totalTrees}");
            EditorGUILayout.EndHorizontal();

            if (treeCounts != null)
            {
                TreePrototype[] prototypes = data.treePrototypes;

                // Prototypes may have changed since the last Refresh
                for (int i = 0; i < Mathf.Min(treeCounts.Length, prototypes.Length); i++)
                {
                    GameObject prefab = prototypes[i].prefab;
                    string label = prefab != null ? prefab.name : "Unknown";
                    EditorGUILayout.LabelField($"🌲 - {label}: {treeCounts[i]} instances");
                }
            }

            EditorGUILayout.Space();
        }

        // Keeps Unity's own TerrainCollider UI instead of replacing it
        private void DrawUnityInspector()
        {
            if (builtInEditor == null)
            {
                var type = TypeCache.GetTypesDerivedFrom<UnityEditor.Editor>().FirstOrDefault(t => t.FullName == "UnityEditor.TerrainColliderEditor");
                if (type != null) builtInEditor = CreateEditor(targets, type);
            }

            if (builtInEditor != null) builtInEditor.OnInspectorGUI();
            else DrawDefaultInspector();
        }
        private int[] CountTrees(TerrainData data)
        {
            var counts = new int[data.treePrototypes.Length];
            foreach (TreeInstance tree in data.treeInstances)
            {
                if (tree.prototypeIndex >= 0 && tree.prototypeIndex < counts.Length)
                    counts[tree.prototypeIndex]++;
            }
            return counts;
        }
    }

    public static class TerrainToCachePose
    {
        private const string MenuPath = "CONTEXT/TerrainCollider/Create Cache Pose Asset";

        [MenuItem(MenuPath)]
        private static void CreateFromMenu(MenuCommand command)
        {
            var collider = (TerrainCollider)command.context;
            Export(collider, collider.terrainData);
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateMenu(MenuCommand command)
        {
            return command.context is TerrainCollider collider && collider.terrainData != null;
        }

        public static void Export(Component comp, TerrainData data)
        {
            string SceneName = GetSceneAssetFolder(comp);
            if (SceneName == null)
            {
                Debug.LogWarning("SceneName is not valid");
                return;
            }

            //string fileName = string.Join("_", comp.gameObject.name.Split(Path.GetInvalidFileNameChars()));
            string path = $"{SceneName}_Terrain.asset";

            CachePoseAsset asset = AssetDatabase.LoadAssetAtPath<CachePoseAsset>(path);
            if (asset == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                {
                    Debug.LogWarning($"Another asset type already exists at {path}", comp);
                    return;
                }
                asset = ScriptableObject.CreateInstance<DefaultCachePoseAsset>();
                AssetDatabase.CreateAsset(asset, path);
            }

            // Updating in place keeps existing references to the asset
            Undo.RecordObject(asset, "Update Cache Pose Asset");
            Fill(asset, comp, data);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(asset);
        }

        // Assets/Scenes/Level1.unity -> Assets/Scenes/Level1
        private static string GetSceneAssetFolder(Component owner)
        {
            string scenePath = owner.gameObject.scene.path;
            if (string.IsNullOrEmpty(scenePath))
            {
                EditorUtility.DisplayDialog("Cache Pose",
                    "Select an object in a saved scene (not an unsaved scene or a prefab).", "OK");
                return null;
            }

            string parent = Path.GetDirectoryName(scenePath).Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(scenePath);
            string folder = $"{parent}/{name}";

            return folder;
        }

        private static void Fill(CachePoseAsset asset, Component comp, TerrainData data)
        {
            TreeInstance[] trees = data.treeInstances;
            Vector3 origin = comp.transform.position;
            TreePrototype[] prototypes = data.treePrototypes;

            for (int i = 0; i < trees.Length; i++)
            {
                var tree = trees[i];
                CachePose NewPose = new CachePose();
                NewPose.pose = new Pose(Vector3.Scale(tree.position, data.size) + origin, Quaternion.Euler(0f, tree.rotation * Mathf.Rad2Deg, 0f));
                NewPose.name = prototypes[tree.prototypeIndex].prefab.name + "_" + i;
                NewPose.tag = "Untagged";
                NewPose.active = true;
                NewPose.scale = new Vector3(tree.widthScale, tree.heightScale, 1);
                asset.AddPose(NewPose);
            }
        }
    }
}