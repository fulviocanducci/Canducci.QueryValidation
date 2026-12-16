using System;
using System.Linq.Expressions;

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

            Type type = Nullable.GetUnderlyingType(typeof(TId)) ?? typeof(TId);

            if (!type.IsValueType)
            {
                return false;
            }

            return Equals(id, Activator.CreateInstance(type));
        }

        internal static bool IsNumericType(Type type)
        {
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Byte:
                case TypeCode.Decimal:
                case TypeCode.Double:
                case TypeCode.Int16:
                case TypeCode.Int32:
                case TypeCode.Int64:
                case TypeCode.SByte:
                case TypeCode.Single:
                case TypeCode.UInt16:
                case TypeCode.UInt32:
                case TypeCode.UInt64:
                    return true;
                default:
                    return false;
            }
        }

        internal static Expression CreateTypedConstant<TValue>(TValue value, Type targetType)
        {
            Type? underlyingType = Nullable.GetUnderlyingType(targetType);

            if (value == null)
            {
                if (targetType.IsValueType && underlyingType == null)
                {
                    throw new ArgumentException("A null value cannot be compared with a non-nullable value type.", nameof(value));
                }

                return Expression.Constant(null, targetType);
            }

            Type valueType = value.GetType();

            if (underlyingType != null && underlyingType.IsAssignableFrom(valueType))
            {
                return Expression.Convert(Expression.Constant(value, underlyingType), targetType);
            }

            if (!targetType.IsAssignableFrom(valueType))
            {
                throw new ArgumentException("The value type is not compatible with the expression type.", nameof(value));
            }

            return Expression.Constant(value, targetType);
        }

        internal static void ArgumentNullExceptionOrContinue<T>(T value, string parameterName)
        {
            if (value is null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }
    }
}
