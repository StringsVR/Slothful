using System;
using System.Collections.Generic;
using System.Text;

namespace Slothful.Common
{
    internal static class Guard
    {
        public static T NotNull<T>(T? value, string paramName) where T : class
        {
            return value ?? throw new ArgumentNullException(paramName);
        }

        public static string NotNullOrWhiteSpace(string? value, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value cannot be null, empty, or whitespace.", paramName);

            return value;
        }

        public static void Condition(bool condition, string message, string? paramName = null)
        {
            if (!condition)
                throw paramName is null ? new ArgumentException(message) : new ArgumentException(message, paramName);
        }
    }
}
