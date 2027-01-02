using System;
using UnityEditor;
using UnityEngine;

namespace RealMethod.Editor
{
    public class PrimitveAssetsRule : CompileRule
    {
        protected override void Initilized()
        {
        }
        public override void OnStartCheck(RuleExecutionMode mode)
        {
            if (!TryToPlayModeState(mode, out var playModeState))
                return;

            var assets = Resources.FindObjectsOfTypeAll<PrimitiveAsset>();
            foreach (var asset in assets)
            {
                if (asset == null)
                    continue;

                if (mode == RuleExecutionMode.EnteredPlayMode && asset is not DataAsset)
                {
                    asset.SendMessage(FunctionNames.AssetPermission, SendMessageOptions.RequireReceiver);
                }

                if (asset.AutoReset(playModeState))
                {
                    asset.SendMessage(FunctionNames.Reset, SendMessageOptions.RequireReceiver);
                }
            }
        }
        public override bool CanCheck(RuleExecutionMode mode, Type type)
        {
            return false;
        }
        public override void OnCheck(Type type)
        {
        }

        private static bool TryToPlayModeState(RuleExecutionMode mode, out PlayModeStateChange state)
        {
            switch (mode)
            {
                case RuleExecutionMode.EnteredEditMode:
                    state = PlayModeStateChange.EnteredEditMode;
                    return true;
                case RuleExecutionMode.ExitingEditMode:
                    state = PlayModeStateChange.ExitingEditMode;
                    return true;
                case RuleExecutionMode.EnteredPlayMode:
                    state = PlayModeStateChange.EnteredPlayMode;
                    return true;
                case RuleExecutionMode.ExitingPlayMode:
                    state = PlayModeStateChange.ExitingPlayMode;
                    return true;
                default:
                    state = default;
                    return false;
            }
        }
    }
}