using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RealMethod.Editor
{
    [CustomEditor(typeof(CachePoseAsset), true)]
    public class CachePoseAssetEditor : UnityEditor.Editor
    {
        // Only expanded indices are stored, so the asset can grow or shrink safely
        private readonly HashSet<int> expanded = new HashSet<int>();

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            var asset = (CachePoseAsset)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            EditorGUILayout.LabelField($"Poses ({asset.Count})", EditorStyles.boldLabel);

            if (asset.Count == 0)
            {
                EditorGUILayout.HelpBox("No poses cached.", MessageType.Info);
                return;
            }

            for (int i = 0; i < asset.Count; i++)
                DrawPose(asset, i);
        }

        private void DrawPose(CachePoseAsset asset, int index)
        {
            string poseName = asset.GetName(index);
            bool wasOpen = expanded.Contains(index);
            bool isOpen = EditorGUILayout.Foldout(wasOpen, $"{index}. {poseName}", true, EditorStyles.foldoutHeader);

            if (isOpen != wasOpen)
            {
                if (isOpen) expanded.Add(index);
                else expanded.Remove(index);
            }

            if (!isOpen) return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                // Add position, rotation, etc. here
                EditorGUILayout.LabelField("Name", poseName);
            }
        }
    }
}