using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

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
            if (type.IsEnum)
            {
                return false;
            }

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

        internal static void ValidateNumericArguments<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value)
        {
            ValidateQueryAndProperty(query, property);
            Expression propertyBody = GetPropertyBody(property);
            Type propertyType = Nullable.GetUnderlyingType(propertyBody.Type) ?? propertyBody.Type;

            if (!IsNumericType(propertyType))
            {
                throw new ArgumentException("The selected property must be numeric.", nameof(property));
            }

            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }
        }


        internal static bool IsMultiplySupportedNumericType(Type type)
        {
            return IsNumericType(type) && type != typeof(ulong);
        }

        internal static void ValidateMultiplyArguments<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value)
        {
            ValidateNumericArguments(query, property, value);
            Type propertyType = Nullable.GetUnderlyingType(property.Body.Type) ?? property.Body.Type;

            if (!IsMultiplySupportedNumericType(propertyType))
            {
                throw new ArgumentException("The selected property type is not supported by all EF Core relational providers.", nameof(property));
            }
        }

        internal static void ValidateBooleanProperty<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property)
        {
            ValidateQueryAndProperty(query, property);
            Expression propertyBody = GetPropertyBody(property);

            if (propertyBody.Type != typeof(bool))
            {
                throw new ArgumentException("The selected property must be a non-nullable Boolean property.", nameof(property));
            }
        }

        internal static void ValidateQueryAndProperty<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property)
        {
            ArgumentNullExceptionOrContinue(query, nameof(query));
            ArgumentNullExceptionOrContinue(property, nameof(property));

            Expression propertyBody = GetPropertyBody(property);

            if (!(propertyBody is MemberExpression member) || !(member.Member is PropertyInfo))
            {
                throw new ArgumentException("The selector must reference a property.", nameof(property));
            }
        }

        internal static void ValidatePredicate<TEntity>(Expression<Func<TEntity, bool>> predicate)
        {
            ArgumentNullExceptionOrContinue(predicate, nameof(predicate));
        }

        internal static Expression GetPropertyBody<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property)
        {
            return property.Body;
        }

        internal static Expression<Func<TEntity, TProperty>> BuildBinaryUpdateExpression<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property, TProperty value, ExpressionType operation)
        {
            Expression propertyBody = GetPropertyBody(property);
            Expression valueExpression = CreateTypedConstant(value, propertyBody.Type);
            Type propertyType = Nullable.GetUnderlyingType(propertyBody.Type) ?? propertyBody.Type;

            if (operation == ExpressionType.Multiply && (propertyType == typeof(byte) || propertyType == typeof(sbyte)))
            {
                Type promotedType = Nullable.GetUnderlyingType(propertyBody.Type) == null ? typeof(int) : typeof(int?);
                Expression left = Expression.Convert(propertyBody, promotedType);
                Expression right = Expression.Convert(valueExpression, promotedType);
                BinaryExpression promotedBody = Expression.MakeBinary(operation, left, right);
                Expression body = Expression.Convert(promotedBody, propertyBody.Type);
                return Expression.Lambda<Func<TEntity, TProperty>>(body, property.Parameters);
            }

            BinaryExpression updateBody = Expression.MakeBinary(operation, propertyBody, valueExpression);
            return Expression.Lambda<Func<TEntity, TProperty>>(updateBody, property.Parameters);
        }

        internal static Expression<Func<TEntity, TProperty>> BuildNotUpdateExpression<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property)
        {
            Expression propertyBody = GetPropertyBody(property);
            UnaryExpression body = Expression.Not(propertyBody);
            return Expression.Lambda<Func<TEntity, TProperty>>(body, property.Parameters);
        }

#if !NET10_0_OR_GREATER
        internal static Expression<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>> BuildSettersExpression<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> value)
        {
            ParameterExpression setters = Expression.Parameter(typeof(SetPropertyCalls<TEntity>), "setters");
            MethodCallExpression body = Expression.Call(setters, SetPropertyMethod<TEntity, TProperty>.Method, property, value);
            return Expression.Lambda<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>>(body, setters);
        }
#endif

        internal static TProperty CreateNumericOne<TProperty>()
        {
            Type propertyType = Nullable.GetUnderlyingType(typeof(TProperty)) ?? typeof(TProperty);
            object value = propertyType == typeof(byte) ? (object)(byte)1
                : propertyType == typeof(sbyte) ? (sbyte)1
                : propertyType == typeof(short) ? (short)1
                : propertyType == typeof(ushort) ? (ushort)1
                : propertyType == typeof(int) ? 1
                : propertyType == typeof(uint) ? 1U
                : propertyType == typeof(long) ? 1L
                : propertyType == typeof(ulong) ? 1UL
                : propertyType == typeof(float) ? 1F
                : propertyType == typeof(double) ? 1D
                : propertyType == typeof(decimal) ? 1M
                : throw new ArgumentException("The selected property must be numeric.", nameof(TProperty));
            return (TProperty)Convert.ChangeType(value, propertyType);
        }

        internal static int ExecuteUpdate<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> update) where TEntity : class
        {
#if NET10_0_OR_GREATER
            return query.ExecuteUpdate(setters => setters.SetProperty(property, update));
#else
            return query.ExecuteUpdate(BuildSettersExpression(property, update));
#endif
        }

        internal static Task<int> ExecuteUpdateAsync<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> update, CancellationToken cancellationToken = default) where TEntity : class
        {
#if NET10_0_OR_GREATER
            return query.ExecuteUpdateAsync(setters => setters.SetProperty(property, update), cancellationToken);
#else
            return query.ExecuteUpdateAsync(BuildSettersExpression(property, update), cancellationToken);
#endif
        }

        internal static void ArgumentNullExceptionOrContinue<T>(T value, string parameterName)
        {
            if (value is null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }

#if !NET10_0_OR_GREATER
        private static class SetPropertyMethod<TEntity, TProperty>
        {
            internal static readonly MethodInfo Method = typeof(SetPropertyCalls<TEntity>)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Single(method => method.Name == "SetProperty"
                    && method.IsGenericMethodDefinition
                    && method.GetParameters().Length == 2
                    && method.GetParameters()[0].ParameterType.IsGenericType
                    && method.GetParameters()[0].ParameterType.GetGenericTypeDefinition() == typeof(Func<,>)
                    && method.GetParameters()[1].ParameterType.IsGenericType
                    && method.GetParameters()[1].ParameterType.GetGenericTypeDefinition() == typeof(Func<,>))
                .MakeGenericMethod(typeof(TProperty));
        }
#endif
    }
}
