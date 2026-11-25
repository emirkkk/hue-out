using System;
using System.Reflection;

namespace StompyRobot.SRDebugger.Scripts
{
    [AttributeUsage(AttributeTargets.Property)]
    public class NumberRangeAttribute : Attribute
    {
        public readonly double Max;
        public readonly double Min;

        public NumberRangeAttribute(double min, double max)
        {
            Min = min;
            Max = max;
        }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public class IncrementAttribute : Attribute
    {
        public readonly double Increment;

        public IncrementAttribute(double increment)
        {
            Increment = increment;
        }
    }

    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Method)]
    public class SortAttribute : Attribute
    {
        public readonly int SortPriority;

        public SortAttribute(int priority)
        {
            SortPriority = priority;
        }
    }

    public readonly struct EnumOption
    {
        public readonly Enum Value;
        public readonly string Name;

        public EnumOption(Enum value, string name)
        {
            Value = value;
            Name = name;
        }
    }

    [AttributeUsage(AttributeTargets.Property)]
    public sealed class EnumOptionsAttribute : Attribute
    {
        private readonly Type providerType;
        private readonly string methodName;

        public EnumOptionsAttribute(Type providerType, string methodName)
        {
            this.providerType = providerType;
            this.methodName = methodName;
        }

        public EnumOption[] GetOptions()
        {
            var method = providerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static);
            return method?.Invoke(null, null) as EnumOption[] ?? Array.Empty<EnumOption>();
        }
    }
}
