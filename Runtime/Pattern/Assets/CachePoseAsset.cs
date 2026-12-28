using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RealMethod
{
    [Serializable]
    public class CachePose
    {
        public string name;
        public int layer;
        public string tag;
        public Pose pose;          // local position + rotation
        public Vector3 scale;      // local scale
        public string parentName;  // empty for the root
        public int parentIndex;    // -1 for the root (safe with duplicate names)
        public bool active;
    }

    public abstract class CachePoseAsset : UniqueAsset, IPoseGenerate, IPoseCapture
    {
        [SerializeField]
        private List<CachePose> _poses = new List<CachePose>();

        // Implement IPoseAsset Interface
        public int Count => _poses.Count;
        public bool IsValid => _poses != null;
        public IReadOnlyList<Pose> Poses => _poses.Select(p => p.pose).ToList();
        public IReadOnlyList<IList> GetCollections() => MakeCollections();
        public void Clear()
        {
            _poses.Clear();
        }
        // Implement IPoseCapture Interface
        void IPoseCapture.Capture(GameObject root)
        {
            _poses.Clear();
            // Parents always come before their children in this array
            Transform[] all = root.GetComponentsInChildren<Transform>(true);

            foreach (Transform t in all)
            {
                bool isRoot = t == root.transform;
                _poses.Add(new CachePose
                {
                    name = t.name,
                    layer = t.gameObject.layer,
                    tag = t.gameObject.tag,
                    pose = new Pose(t.localPosition, t.localRotation),
                    scale = t.localScale,
                    parentName = isRoot ? "" : t.parent.name,
                    parentIndex = isRoot ? -1 : Array.IndexOf(all, t.parent),
                    active = t.gameObject.activeSelf
                });
                PostCapture(t);
            }
        }
        // Implement IPoseGenerate Interface
        GameObject IPoseGenerate.Generate(Transform parent)
        {
            var created = new List<GameObject>(_poses.Count);

            foreach (CachePose data in _poses)
            {
                var go = new GameObject(data.name);
                go.layer = data.layer;
                go.tag = data.tag;

                Transform p = data.parentIndex < 0 ? parent : created[data.parentIndex].transform;
                go.transform.SetParent(p, false);
                go.transform.localPosition = data.pose.position;
                go.transform.localRotation = data.pose.rotation;
                go.transform.localScale = data.scale;
                created.Add(go);
                PostGenerate(go);
            }

            // Apply active state after the hierarchy is complete
            for (int i = 0; i < created.Count; i++)
                created[i].SetActive(_poses[i].active);

            return created.Count > 0 ? created[0] : null;
        }

        // public Functions
        public IReadOnlyList<CachePose> Cache => _poses;
        public IReadOnlyList<int> ParentIndexes => _poses.ConvertAll(o => o.parentIndex);
        public int[] GetIndexesByLayer(int targetLayer) => FindIndexes(i => _poses[i].layer == targetLayer);
        public int[] GetChildIndexes(int parentIndex) => FindIndexes(i => _poses[i].parentIndex == parentIndex);
        public int[] GetRootIndexes() => GetChildIndexes(-1);
        public CachePose GetParentPose(int index) => _poses[index].parentIndex < 0 ? default : _poses[_poses[index].parentIndex];
        public CachePose GetRootPose()
        {
            int root = _poses.FindIndex(o => o.parentIndex < 0);
            return root < 0 ? default : _poses[root];
        }
        public int GetParentIndex(int index) => _poses[index].parentIndex;
        public string GetTagName(int index) => _poses[index].tag;
        public int GetLayer(int index) => _poses[index].layer;
        public string GetName(int index) => _poses[index].name;
        public string GetPath(int index)
        {
            string path = _poses[index].name;
            for (int p = _poses[index].parentIndex; p >= 0; p = _poses[p].parentIndex)
                path = _poses[p].name + "/" + path;
            return path;
        }
        public int GetDepth(int index)
        {
            int depth = 0;
            for (int p = _poses[index].parentIndex; p >= 0; p = _poses[p].parentIndex)
                depth++;
            return depth;
        }
        public void SetPose(int index, CachePose Newpose) => _poses[index] = Newpose;
        public void SetParentIndex(int index, int parentIndex)
        {
            for (int p = parentIndex; p >= 0; p = _poses[p].parentIndex)
                if (p == index)
                    throw new ArgumentException("This parent would create a loop.");

            _poses[index].parentIndex = parentIndex;
            RefreshParentNames();
        }
        public void SetLayer(int index, int layer) => _poses[index].layer = layer;
        public void SetName(int index, string name) => _poses[index].name = name;
        public void AddPose(CachePose NewPose) => _poses.Add(NewPose);
        public void RemovePose(int index)
        {
            if (index < 0 || index >= _poses.Count)
                return;

            _poses.RemoveAt(index);
        }
        public int FindByName(string targetName)
        {
            return _poses.FindIndex(x => x.name == targetName);
        }

        // Private Functions
        private int[] FindIndexes(Predicate<int> match)
        {
            var result = new List<int>();
            for (int i = 0; i < _poses.Count; i++)
                if (match(i)) result.Add(i);
            return result.ToArray();
        }
        private void RefreshParentNames()
        {
            foreach (CachePose o in _poses)
                o.parentName = o.parentIndex < 0 ? "" : _poses[o.parentIndex].name;
        }

        // Virtual Methods
        protected virtual IReadOnlyList<IList> MakeCollections()
        {
            return new IList[] { _poses };
        }

        // Abstractions Methods
        protected abstract void PostCapture(Transform t);
        protected abstract void PostGenerate(GameObject obj);
    }



}