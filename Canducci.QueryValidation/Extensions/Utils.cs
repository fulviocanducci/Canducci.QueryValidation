using Microsoft.EntityFrameworkCore.Query;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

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
            return property.Body is UnaryExpression unary && unary.NodeType == ExpressionType.Convert ? unary.Operand : property.Body;
        }

        internal static Expression<Func<TEntity, TProperty>> BuildBinaryUpdateExpression<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property, TProperty value, ExpressionType operation)
        {
            Expression propertyBody = GetPropertyBody(property);
            Expression valueExpression = CreateTypedConstant(value, propertyBody.Type);
            BinaryExpression body = Expression.MakeBinary(operation, propertyBody, valueExpression);
            return Expression.Lambda<Func<TEntity, TProperty>>(body, property.Parameters);
        }

        internal static Expression<Func<TEntity, TProperty>> BuildNotUpdateExpression<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property)
        {
            Expression propertyBody = GetPropertyBody(property);
            UnaryExpression body = Expression.Not(propertyBody);
            return Expression.Lambda<Func<TEntity, TProperty>>(body, property.Parameters);
        }

        internal static Expression<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>> BuildSettersExpression<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> value)
        {
            ParameterExpression setters = Expression.Parameter(typeof(SetPropertyCalls<TEntity>), "setters");
            MethodCallExpression body = Expression.Call(setters, SetPropertyMethod<TEntity, TProperty>.Method, property, value);
            return Expression.Lambda<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>>(body, setters);
        }

        internal static void ArgumentNullExceptionOrContinue<T>(T value, string parameterName)
        {
            if (value is null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }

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
    }
}
