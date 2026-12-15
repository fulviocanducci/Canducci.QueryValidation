using System;

namespace Canducci.QueryValidation.Extensions
{
    internal static class Utils
    {
        internal static bool IsDefaultId<TId>(TId? id)
        {
            if (id == null)
            {
                return true;
            }
            Type? type = Nullable.GetUnderlyingType(typeof(TId)) ?? typeof(TId);
            if (!type.IsValueType)
            {
                return false;
            }
            return Equals(id, Activator.CreateInstance(type));
        }

        internal static void ArgumentNullExceptionOrContinue<T>(T value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
        }
    }
}