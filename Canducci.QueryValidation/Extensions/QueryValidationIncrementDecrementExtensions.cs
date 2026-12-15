using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Canducci.QueryValidation.Extensions
{
    public static class QueryValidationIncrementDecrementExtensions
    {
        public static int IncrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value)
            where TEntity : class
        {
            ValidateArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> updateExpression = BuildUpdateExpression(property, value, ExpressionType.Add);
            #if NET10_0_OR_GREATER
            return query.ExecuteUpdate(setters => setters.SetProperty(property, updateExpression));
#else
            return query.ExecuteUpdate(BuildSetPropertyExpression(property, updateExpression));
#endif
        }

        public static Task<int> IncrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, CancellationToken cancellationToken = default)
            where TEntity : class
        {
            ValidateArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> updateExpression = BuildUpdateExpression(property, value, ExpressionType.Add);
            #if NET10_0_OR_GREATER
            return query.ExecuteUpdateAsync(setters => setters.SetProperty(property, updateExpression), cancellationToken);
#else
            return query.ExecuteUpdateAsync(BuildSetPropertyExpression(property, updateExpression), cancellationToken);
#endif
        }

        public static int DecrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value)
            where TEntity : class
        {
            ValidateArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> updateExpression = BuildUpdateExpression(property, value, ExpressionType.Subtract);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdate(setters => setters.SetProperty(property, updateExpression));
#else
            return query.ExecuteUpdate(BuildSetPropertyExpression(property, updateExpression));
#endif
        }

        public static Task<int> DecrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, CancellationToken cancellationToken = default)
            where TEntity : class
        {
            ValidateArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> updateExpression = BuildUpdateExpression(property, value, ExpressionType.Subtract);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdateAsync(setters => setters.SetProperty(property, updateExpression), cancellationToken);
#else
            return query.ExecuteUpdateAsync(BuildSetPropertyExpression(property, updateExpression), cancellationToken);
#endif
        }

        private static Expression<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>> BuildSetPropertyExpression<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> value)
        {
            ParameterExpression setters = Expression.Parameter(typeof(SetPropertyCalls<TEntity>), "setters");
            MethodInfo method = typeof(SetPropertyCalls<TEntity>).GetMethods()
                .Single(m => m.Name == "SetProperty" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType.GetGenericTypeDefinition() == typeof(Func<,>) && m.GetParameters()[1].ParameterType.GetGenericTypeDefinition() == typeof(Func<,>))
                .MakeGenericMethod(typeof(TProperty));
            MethodCallExpression call = Expression.Call(setters, method, property, value);
            return Expression.Lambda<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>>(call, setters);
        }

        private static void ValidateArguments<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value)
        {
            Utils.ArgumentNullExceptionOrContinue(query, nameof(query));
            Utils.ArgumentNullExceptionOrContinue(property, nameof(property));

            Type propertyType = Nullable.GetUnderlyingType(property.Body.Type) ?? property.Body.Type;

            if (!IsNumericType(propertyType))
            {
                throw new ArgumentException("The selected property must be numeric.", nameof(property));
            }

            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }
        }

        private static Expression<Func<TEntity, TProperty>> BuildUpdateExpression<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property, TProperty value, ExpressionType operation)
        {
            Expression valueExpression = Utils.CreateTypedConstant(value, property.Body.Type);
            BinaryExpression body = Expression.MakeBinary(operation, property.Body, valueExpression);
            return Expression.Lambda<Func<TEntity, TProperty>>(body, property.Parameters);
        }

        private static bool IsNumericType(Type type)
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
    }
}
