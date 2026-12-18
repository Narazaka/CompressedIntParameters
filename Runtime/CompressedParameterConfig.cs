using nadena.dev.modular_avatar.core;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Narazaka.VRChat.CompressedIntParameters.Editor")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Narazaka.VRChat.CompressedIntParameters.Tests.Editor")]

namespace Narazaka.VRChat.CompressedIntParameters
{
    [Serializable]
    public class CompressedParameterConfig
    {
        internal const float VALUE_EPSILON = 0.000001f;

        public static CompressedParameterConfig From(ParameterConfig parameter, int maxValue)
        {
            var reasons = ValidateParameterConfigInput(parameter).ToArray();
            if (reasons.Any()) throw new InvalidParameterConfigInputException(reasons);

            var compressed = new CompressedParameterConfig
            {
                name = parameter.nameOrPrefix,
                remapTo = parameter.remapTo,
                internalParameter = parameter.internalParameter,
                defaultValue = parameter.defaultValue,
                saved = parameter.saved,
                hasExplicitDefaultValue = parameter.hasExplicitDefaultValue,
                maxValue = maxValue,
            };
            return compressed;
        }

        public static IEnumerable<string> ValidateParameterConfigInput(ParameterConfig parameter)
        {
            if (parameter.syncType != ParameterSyncType.Int) yield return "syncType = Int";
            if (parameter.localOnly) yield return "localOnly = false";
            if (parameter.isPrefix) yield return "isPrefix = false";
        }

        public static CompressedParameterConfig From(ParameterConfig parameter, int stepCount, float minValue = -1f, float maxValue = 1f)
        {
            var reasons = ValidateFloatParameterConfigInput(parameter).ToArray();
            if (reasons.Any()) throw new InvalidParameterConfigInputException(reasons);

            return new CompressedParameterConfig
            {
                type = CompressedParameterType.Float,
                name = parameter.nameOrPrefix,
                remapTo = parameter.remapTo,
                internalParameter = parameter.internalParameter,
                defaultValue = parameter.defaultValue,
                saved = parameter.saved,
                hasExplicitDefaultValue = parameter.hasExplicitDefaultValue,
                stepCount = stepCount,
                floatMinValue = minValue,
                floatMaxValue = maxValue,
            };
        }

        public static IEnumerable<string> ValidateFloatParameterConfigInput(ParameterConfig parameter)
        {
            if (parameter.syncType != ParameterSyncType.Float) yield return "syncType = Float";
            if (parameter.localOnly) yield return "localOnly = false";
            if (parameter.isPrefix) yield return "isPrefix = false";
        }

        public IEnumerable<string> ValidateForBuild()
        {
            if (string.IsNullOrEmpty(name)) yield return "name is empty";
            if (type == CompressedParameterType.Float)
            {
                if (stepCount < 2 || stepCount > 128) yield return $"stepCount must be 2..128, got {stepCount}";
                if (floatMinValue < -1f || floatMinValue > 1f) yield return $"floatMinValue must be in [-1, 1], got {floatMinValue}";
                if (floatMaxValue < -1f || floatMaxValue > 1f) yield return $"floatMaxValue must be in [-1, 1], got {floatMaxValue}";
                if (floatMinValue >= floatMaxValue) yield return $"floatMinValue must be less than floatMaxValue, got [{floatMinValue}, {floatMaxValue}]";
            }
            else
            {
                if (maxValue < 1 || maxValue > 127) yield return $"maxValue must be 1..127, got {maxValue}";
            }
        }

        public class InvalidParameterConfigInputException : Exception
        {
            internal InvalidParameterConfigInputException(IEnumerable<string> reasons) : base($"CompressedParameterConfig can only be created from ParameterConfig with: {string.Join(", ", reasons)}") { }
        }

        // ParameterConfig
        // public ParameterConfig parameter;
        public string name;
        public string BitName(int bit) => $"{name}.bit.{bit}";
        public string remapTo;
        public bool internalParameter;

        public float defaultValue;
        public bool saved;

        public bool hasExplicitDefaultValue;

        // type discriminator (default = Int で既存データ互換)
        public CompressedParameterType type;

        // compressed
        public int maxValue = 1;

        // Float 専用
        public float floatMinValue = -1f;
        public float floatMaxValue = 1f;
        // Float 専用: 段階数 (2..128)。bits は Bits(stepCount - 1) で導出
        public int stepCount = 15;

        public static int Bits(int maxValue) => maxValue == 0 ? 0 : Mathf.CeilToInt(Mathf.Log(maxValue + 1, 2));

#if CIP_SDK_BIT_WIDTH && CIP_MA_BIT_WIDTH
        public static readonly bool NativeBitWidthAvailable = true;
#else
        public static readonly bool NativeBitWidthAvailable = false;
#endif

        public bool TryGetNativeBitWidth(out int bitWidth, out bool unsignedFloat)
        {
            bitWidth = 0;
            unsignedFloat = false;
            if (!NativeBitWidthAvailable) return false;
            if (type == CompressedParameterType.Float)
            {
                if (floatMinValue == -1f && floatMaxValue == 1f) unsignedFloat = false;
                else if (floatMinValue == 0f && floatMaxValue == 1f) unsignedFloat = true;
                else return false;
                bitWidth = Bits(stepCount);
                return stepCount == (1 << bitWidth) - 1 && bitWidth >= 2 && bitWidth <= 8;
            }
            if (maxValue < 1) return false;
            bitWidth = Bits(maxValue);
            return bitWidth >= 2 && bitWidth <= 8;
        }

        public bool UseNativeBitWidth => TryGetNativeBitWidth(out _, out _);

        public IEnumerable<ParameterConfig> ToParameterConfigs()
        {
#if CIP_SDK_BIT_WIDTH && CIP_MA_BIT_WIDTH
            if (TryGetNativeBitWidth(out var bitWidth, out var unsignedFloat))
            {
                return new[]
                {
                    new ParameterConfig
                    {
                        nameOrPrefix = name,
                        remapTo = remapTo,
                        internalParameter = internalParameter,
                        isPrefix = false,
                        syncType = type == CompressedParameterType.Float ? ParameterSyncType.Float : ParameterSyncType.Int,
                        localOnly = false,
                        bitWidth = bitWidth,
                        representation = type == CompressedParameterType.Float && !unsignedFloat ? ParameterRepresentation.Signed : ParameterRepresentation.Unsigned,
                        defaultValue = defaultValue,
                        saved = saved,
                        hasExplicitDefaultValue = hasExplicitDefaultValue,
                    },
                };
            }
#endif
            if (type == CompressedParameterType.Float) return ToFloatParameterConfigs();
            return ToIntParameterConfigs();
        }

        internal IEnumerable<ParameterConfig> ToIntParameterConfigs()
        {
            if (maxValue == 0) yield break;
            var defaultValueInt = Mathf.RoundToInt(defaultValue);
            var intBits = Bits(maxValue);

            for (int i = 0; i < intBits; i++)
            {
                yield return new ParameterConfig
                {
                    nameOrPrefix = BitName(i),
                    remapTo = string.IsNullOrEmpty(remapTo) ? remapTo : $"{remapTo}.bit.{i}",
                    internalParameter = internalParameter,
                    isPrefix = false,
                    syncType = ParameterSyncType.Bool,
                    localOnly = false,
                    defaultValue = IntBit(defaultValueInt, i),
                    saved = saved,
                    hasExplicitDefaultValue = hasExplicitDefaultValue,
                };
            }
            yield return new ParameterConfig
            {
                nameOrPrefix = name,
                remapTo = remapTo,
                internalParameter = internalParameter,
                isPrefix = false,
                syncType = ParameterSyncType.Int,
                localOnly = true,
                defaultValue = defaultValue,
                saved = saved,
                hasExplicitDefaultValue = hasExplicitDefaultValue,
            };
        }

        IEnumerable<ParameterConfig> ToFloatParameterConfigs()
        {
            if (stepCount < 2) yield break;
            var bitCount = Bits(stepCount - 1);
            var defaultIndex = FloatToIndex(defaultValue, stepCount, floatMinValue, floatMaxValue);

            for (int i = 0; i < bitCount; i++)
            {
                yield return new ParameterConfig
                {
                    nameOrPrefix = BitName(i),
                    remapTo = string.IsNullOrEmpty(remapTo) ? remapTo : $"{remapTo}.bit.{i}",
                    internalParameter = internalParameter,
                    isPrefix = false,
                    syncType = ParameterSyncType.Bool,
                    localOnly = false,
                    defaultValue = IntBit(defaultIndex, i),
                    saved = saved,
                    hasExplicitDefaultValue = hasExplicitDefaultValue,
                };
            }
            yield return new ParameterConfig
            {
                nameOrPrefix = name,
                remapTo = remapTo,
                internalParameter = internalParameter,
                isPrefix = false,
                syncType = ParameterSyncType.Float,
                localOnly = true,
                defaultValue = defaultValue,
                saved = saved,
                hasExplicitDefaultValue = hasExplicitDefaultValue,
            };
        }

        internal static float IntBit(int value, int bit)
        {
            return IntBitBool(value, bit) ? 1 : 0;
        }

        internal static bool IntBitBool(int value, int bit)
        {
            return (value & (1 << bit)) != 0;
        }

        public static float FloatStep(int stepCount, float minValue, float maxValue)
        {
            return (maxValue - minValue) / (stepCount - 1);
        }

        public static int FloatToIndex(float value, int stepCount, float minValue, float maxValue)
        {
            var clamped = Mathf.Clamp(value, minValue, maxValue);
            var t = (clamped - minValue) / (maxValue - minValue);
            return Mathf.Clamp(Mathf.RoundToInt(t * (stepCount - 1)), 0, stepCount - 1);
        }

        public static float IndexToFloat(int index, int stepCount, float minValue, float maxValue)
        {
            return minValue + index * FloatStep(stepCount, minValue, maxValue);
        }
    }
}
