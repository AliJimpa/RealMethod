using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;


namespace RealMethod.Editor
{
    /// <summary>
    /// Base class for creating custom compile-time or editor-time validation rules.
    /// Rules are instantiated by CompileGuard and triggered automatically depending
    /// on the selected <see cref="RuleExecutionMode"/>.
    /// </summary>
    public abstract class CompileRule
    {
        /// <summary>
        /// Defines when a <see cref="CompileRule"/> should be executed by <see cref="CompileGuard"/>.
        /// This controls which editor event triggers the rule validation.
        /// </summary>
        public enum RuleExecutionMode
        {
            /// <summary>
            /// Rule runs after Unity finishes compiling scripts.
            /// Triggered by <see cref="CompilationPipeline.compilationFinished"/>.
            /// Useful for validating code structure or assets after compilation.
            /// </summary>
            AfterCompilation = 0,
            /// <summary>
            /// Rule runs on the editor update loop after the editor loads.
            /// Triggered using <see cref="EditorApplication.delayCall"/>.
            /// Useful for checks that should occur once the editor is ready.
            /// </summary>
            EditorStartup = 1,
            /// <summary>
            /// Rule runs after the editor has fully returned to Edit Mode.
            /// The editor is back to its normal editing state.
            /// </summary>
            EnteredEditMode = 2,
            /// <summary>
            /// Rule runs when the editor is about to leave Edit Mode and start entering Play Mode.
            /// This happens before Play Mode is fully active.
            /// </summary>
            ExitingEditMode = 3,
            /// <summary>
            /// Rule runs after the editor has fully entered Play Mode.
            /// Game logic is now running.
            /// </summary>
            EnteredPlayMode = 4,
            /// <summary>
            /// Rule runs when the editor is about to stop Play Mode and return to Edit Mode.
            /// Game execution is shutting down.
            /// </summary>
            ExitingPlayMode = 5,
        }


        protected CompileRule()
        {
            Initilized();
        }


        /// <summary>
        /// Called automatically right after the rule is constructed.
        /// Use this to initialize internal data, cache values, or set up
        /// anything needed before the rule is used by CompileGuard.
        /// </summary>
        protected abstract void Initilized();
        /// <summary>
        /// Performs rule initialization for the specified execution mode.
        /// This method is called once per mode before any type scanning or rule checks begin.
        /// Use it to reset internal state, prepare data, or configure the rule.
        /// </summary>
        /// <param name="mode">The execution mode for the current validation pass.</param>
        public abstract void OnStartCheck(RuleExecutionMode mode);
        /// <summary>
        /// Determines whether this rule can perform a check using the specified
        /// execution mode and target type. Override this method in derived classes
        /// to define which modes and types the rule supports.
        /// </summary>
        /// <param name="mode">The rule execution mode being requested.</param>
        /// <param name="type">The target data type to evaluate.</param>
        /// <returns>
        /// True if the rule can check the given mode and type; otherwise, false.
        /// </returns>
        public abstract bool CanCheck(RuleExecutionMode mode, Type type);
        /// <summary>
        /// Called when CompileGuard finds a type that inherits from the rule's base type.
        /// Implement validation logic here. This method is invoked automatically for each
        /// matching type during the selected rule mode.
        /// </summary>
        /// <param name="type">
        /// The discovered type that matches <see cref="CanCheck"/>.
        /// </param>
        public abstract void OnCheck(Type type);
    }


    /// <summary>
    /// Decodes IL byte arrays instruction-by-instruction so rules never misinterpret
    /// operand bytes as opcodes or read past the end of the IL buffer.
    /// </summary>
    internal static class ILInstructionReader
    {
        private static readonly OpCode[] SingleByteOpCodes = new OpCode[0x100];
        private static readonly OpCode[] MultiByteOpCodes = new OpCode[0x100];

        static ILInstructionReader()
        {
            foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType != typeof(OpCode))
                    continue;

                var op = (OpCode)field.GetValue(null);
                ushort value = unchecked((ushort)op.Value);
                if (value < 0x100)
                {
                    SingleByteOpCodes[value] = op;
                }
                else if ((value & 0xFF00) == 0xFE00)
                {
                    MultiByteOpCodes[value & 0xFF] = op;
                }
            }
        }

        public static IEnumerable<(OpCode OpCode, int OperandOffset)> Read(byte[] il)
        {
            if (il == null || il.Length == 0)
                yield break;

            int pos = 0;
            while (pos < il.Length)
            {
                OpCode op;
                byte first = il[pos++];
                if (first == 0xFE)
                {
                    if (pos >= il.Length)
                        yield break;
                    op = MultiByteOpCodes[il[pos++]];
                }
                else
                {
                    op = SingleByteOpCodes[first];
                }

                int operandOffset = pos;
                int size = GetOperandSize(op.OperandType, il, operandOffset);
                if (size < 0 || operandOffset + size > il.Length)
                    yield break;

                yield return (op, operandOffset);
                pos += size;
            }
        }

        public static MethodBase ResolveMethod(MethodInfo owner, byte[] il, int operandOffset)
        {
            if (owner == null || il == null || operandOffset + 4 > il.Length)
                return null;

            try
            {
                int token = BitConverter.ToInt32(il, operandOffset);
                var typeArgs = owner.DeclaringType != null && owner.DeclaringType.IsGenericType
                    ? owner.DeclaringType.GetGenericArguments()
                    : null;
                var methodArgs = owner.IsGenericMethod ? owner.GetGenericArguments() : null;
                return owner.Module.ResolveMethod(token, typeArgs, methodArgs);
            }
            catch
            {
                return null;
            }
        }

        private static int GetOperandSize(OperandType operandType, byte[] il, int offset)
        {
            return operandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineBrTarget or OperandType.InlineField or OperandType.InlineI
                    or OperandType.InlineMethod or OperandType.InlineSig or OperandType.InlineString
                    or OperandType.InlineTok or OperandType.InlineType or OperandType.ShortInlineR => 4,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => offset + 4 <= il.Length
                    ? 4 + BitConverter.ToInt32(il, offset) * 4
                    : -1,
                _ => -1,
            };
        }
    }


    /// <summary>
    /// Central system that discovers and executes all CompileRule instances.
    /// It triggers rules during compilation or editor updates depending on their mode,
    /// and passes every project type that matches the rule's base type.
    /// </summary>
    [InitializeOnLoad]
    public static class CompileGuard
    {
        private static ProjectSettingAsset _projectSettingCache;
        private static ProjectSettingAsset ProjectSetting
        {
            get
            {
                if (_projectSettingCache == null)
                {
                    RM_Editor.TryLoadProjectSettingAsset(out _projectSettingCache);
                }
                return _projectSettingCache;
            }
        }

        private static System.Reflection.Assembly[] _assemblies;
        private static CompileRule[] _rules;
        private static bool _initialized;

        public static readonly Type[] DefaultRuls = new Type[4]
        {
            // Array of rules that should be run by default for RealMethod
            typeof(ConfigAssetsRule),
            typeof(ServiceRule),
            typeof(PrimitveAssetsRule),
            typeof(PureRule),
        };


        static CompileGuard()
        {
            if (ProjectSetting == null || !ProjectSetting.CanCompile())
                return;

            if (_initialized)
                return;
            _initialized = true;

            CompilationPipeline.compilationFinished += OnCompilationFinished;
            EditorApplication.delayCall += OnEditorUpdated;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnCompilationFinished(object obj)
        {
            CheckRules(CompileRule.RuleExecutionMode.AfterCompilation);
        }
        private static void OnEditorUpdated()
        {
            CheckRules(CompileRule.RuleExecutionMode.EditorStartup);
        }
        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            var mode = state switch
            {
                PlayModeStateChange.EnteredEditMode => CompileRule.RuleExecutionMode.EnteredEditMode,
                PlayModeStateChange.ExitingEditMode => CompileRule.RuleExecutionMode.ExitingEditMode,
                PlayModeStateChange.EnteredPlayMode => CompileRule.RuleExecutionMode.EnteredPlayMode,
                PlayModeStateChange.ExitingPlayMode => CompileRule.RuleExecutionMode.ExitingPlayMode,
                _ => (CompileRule.RuleExecutionMode)(-1),
            };

            if ((int)mode >= 0)
                CheckRules(mode);
        }


        // Checking process
        private static void CheckRules(CompileRule.RuleExecutionMode mode)
        {
            if (ProjectSetting == null)
                return;

            if (_rules == null && !TryLoadRules())
                return;

            if (_rules.Length == 0)
                return;

            _assemblies ??= AppDomain.CurrentDomain.GetAssemblies();

            // StartMode
            for (int i = 0; i < _rules.Length; i++)
            {
                _rules[i].OnStartCheck(mode);
            }

            // Checking
            foreach (var assembly in _assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types;
                }
                catch
                {
                    continue;
                }

                if (types == null)
                    continue;

                foreach (var type in types)
                {
                    if (type == null)
                        continue;

                    for (int i = 0; i < _rules.Length; i++)
                    {
                        var rule = _rules[i];
                        if (!rule.CanCheck(mode, type))
                            continue;

                        rule.OnCheck(type);
                    }
                }
            }
        }

        private static bool TryLoadRules()
        {
            Type[] ruleTypes;
            try
            {
                ruleTypes = ProjectSetting.GetCompileRules();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to read CompileGuard rules from ProjectSetting: {ex.Message}");
                _rules = Array.Empty<CompileRule>();
                return false;
            }

            if (ruleTypes == null || ruleTypes.Length == 0)
            {
                Debug.LogError("ProjectSetting didn't have any CompileRule configured, but CompileGuard is enabled.");
                _rules = Array.Empty<CompileRule>();
                return false;
            }

            var loaded = new List<CompileRule>(ruleTypes.Length);
            foreach (var ruleType in ruleTypes)
            {
                if (ruleType == null)
                    continue;

                if (!typeof(CompileRule).IsAssignableFrom(ruleType) || ruleType.IsAbstract)
                {
                    Debug.LogError($"Type '{ruleType}' is not a concrete CompileRule.");
                    continue;
                }

                try
                {
                    loaded.Add((CompileRule)Activator.CreateInstance(ruleType));
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Failed to instantiate '{ruleType}': {ex.Message}");
                }
            }

            _rules = loaded.ToArray();
            return _rules.Length > 0;
        }
    }
}
