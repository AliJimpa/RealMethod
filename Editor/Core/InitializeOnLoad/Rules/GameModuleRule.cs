using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace RealMethod.Editor
{
    public class ServiceRule : CompileRule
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
            return mode == RuleExecutionMode.AfterCompilation && type.IsSubclassOf(typeof(GameModule));
        }
        public override void OnCheck(Type type)
        {
            // Check for static methods (ignore compiler-generated helpers)
            var methods = type.GetMethods(
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Static |
                BindingFlags.DeclaredOnly
            );

            foreach (var method in methods)
            {
                if (method.IsDefined(typeof(CompilerGeneratedAttribute), false))
                    continue;

                Debug.LogError($"Module '{type.FullName}' contains static method '{method.Name}'. Static methods are not allowed in GameModule classes.");
            }
        }
    }
}