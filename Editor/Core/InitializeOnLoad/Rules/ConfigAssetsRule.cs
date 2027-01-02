using System;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace RealMethod.Editor
{
    public class ConfigAssetsRule : CompileRule
    {
        // CompileRule Methods
        protected override void Initilized()
        {
        }
        public override void OnStartCheck(RuleExecutionMode mode)
        {
        }
        public override bool CanCheck(RuleExecutionMode mode, Type type)
        {
            return mode == RuleExecutionMode.EditorStartup && type.IsSubclassOf(typeof(ConfigAsset));
        }
        public override void OnCheck(Type type)
        {
            // Check fields
            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            foreach (var field in fields)
            {
                if (!field.IsInitOnly && !field.IsLiteral && !field.IsDefined(typeof(SerializeField), false))
                {
                    Debug.LogError($"'{type.Name}' has non-readonly field '{field.Name}' — only readonly or [SerializeField] fields are allowed in ConfigAsset-derived classes.");
                }
            }

            // Check methods
            var methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
            foreach (var method in methods)
            {
                if (method.IsSpecialName || method.IsConstructor)
                    continue;

                if (ViolatesPureMethodRules(method))
                {
                    Debug.LogError($"'{type.Name}' public method '{method.Name}' modifies state — only pure getter/return methods are allowed in ConfigAsset-derived classes.");
                }
            }
        }


        // Functions
        private static bool ViolatesPureMethodRules(MethodInfo method)
        {
            var body = method.GetMethodBody();
            var il = body?.GetILAsByteArray();
            if (il == null)
                return false;

            foreach (var (op, operandOffset) in ILInstructionReader.Read(il))
            {
                // Store field (stfld or stsfld)
                if (op == OpCodes.Stfld || op == OpCodes.Stsfld)
                    return true;

                // Call or callvirt invoking a property setter
                if (op == OpCodes.Call || op == OpCodes.Callvirt)
                {
                    var target = ILInstructionReader.ResolveMethod(method, il, operandOffset);
                    if (target != null && target.Name.StartsWith("set_", StringComparison.Ordinal))
                        return true;
                }
            }

            return false;
        }
    }
}