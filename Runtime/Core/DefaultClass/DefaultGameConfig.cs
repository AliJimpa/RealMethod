using UnityEngine;

namespace RealMethod
{
    public sealed class DefaultGameConfig : GameConfig
    {
        private void OnEnable()
        {
            if (HasCloneName())
            {
                Debug.LogError($"GameConfig Can't Clone at Runtime, NewFile Removed!");
                Destroy(this);
                return;
            }
        }

        protected override void EnsureAssetPermission()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (HasCloneName())
            {
                Debug.LogError($"[{name}] DefaultGameConfig cannot clone at runtime. NewAsset has been removed!");
                DestroyImmediate(this);
            }
#endif
        }

#if UNITY_EDITOR
        protected override string GetInspectorInfo()
        {
            return "Empty";
        }
#endif
    }
}