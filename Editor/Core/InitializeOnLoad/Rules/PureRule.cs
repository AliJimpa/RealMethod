using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace RealMethod.Editor
{
    public class PureRule : CompileRule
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
            return mode == RuleExecutionMode.AfterCompilation;
        }
        public override void OnCheck(Type type)
        {
            var methods = type.GetMethods(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly);

            foreach (var method in methods)
            {
                if (!method.IsDefined(typeof(PureAttribute), false))
                    continue;

                var visited = new HashSet<MethodInfo>();
                if (!IsMethodPure(method, visited))
                {
                    Debug.LogError(
                        $"PURE METHOD VIOLATION in {type.FullName}.{method.Name}(): " +
                        "This method is marked [Pure] but mutates state or calls an impure method.");
                }
            }
        }


        private static bool IsMethodPure(MethodInfo method, HashSet<MethodInfo> visited)
        {
            if (method == null || !visited.Add(method))
                return true;

            if (method.IsSpecialName && method.Name.StartsWith("set_", StringComparison.Ordinal))
                return false;

            var body = method.GetMethodBody();
            var il = body?.GetILAsByteArray();
            if (il == null)
                return true; // extern / abstract methods cannot be inspected

            foreach (var (op, operandOffset) in ILInstructionReader.Read(il))
            {
                // Field mutations (stfld or stsfld)
                if (op == OpCodes.Stfld || op == OpCodes.Stsfld)
                    return false;

                // Method calls (call or callvirt)
                if (op == OpCodes.Call || op == OpCodes.Callvirt)
                {
                    var calledMethod = ILInstructionReader.ResolveMethod(method, il, operandOffset) as MethodInfo;
                    if (calledMethod == null)
                        continue;

                    if (calledMethod.IsDefined(typeof(PureAttribute), false))
                        continue;

                    if (!IsMethodPure(calledMethod, visited))
                        return false;
                }
            }

            return true;
        }
    }
}