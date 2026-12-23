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
    public static class QueryValidationIncrementDecrementExtensions
    {
        public static int IncrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value) where TEntity : class
        {
            ValidateArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = BuildUpdateExpression(property, value, ExpressionType.Add);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdate(setters => setters.SetProperty(property, update));
#else
            return query.ExecuteUpdate(BuildSettersExpression(property, update));
#endif
        }

        public static Task<int> IncrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, CancellationToken cancellationToken = default) where TEntity : class
        {
            ValidateArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = BuildUpdateExpression(property, value, ExpressionType.Add);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdateAsync(setters => setters.SetProperty(property, update), cancellationToken);
#else
            return query.ExecuteUpdateAsync(BuildSettersExpression(property, update), cancellationToken);
#endif
        }

        public static int DecrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value) where TEntity : class
        {
            ValidateArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = BuildUpdateExpression(property, value, ExpressionType.Subtract);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdate(setters => setters.SetProperty(property, update));
#else
            return query.ExecuteUpdate(BuildSettersExpression(property, update));
#endif
        }

        public static Task<int> DecrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, CancellationToken cancellationToken = default) where TEntity : class
        {
            ValidateArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = BuildUpdateExpression(property, value, ExpressionType.Subtract);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdateAsync(setters => setters.SetProperty(property, update), cancellationToken);
#else
            return query.ExecuteUpdateAsync(BuildSettersExpression(property, update), cancellationToken);
#endif
        }

        public static int IncrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property) where TEntity : class
        {
            return query.IncrementBy(property, CreateDefaultIncrementValue<TProperty>());
        }

        public static Task<int> IncrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, CancellationToken cancellationToken = default) where TEntity : class
        {
            return query.IncrementByAsync(property, CreateDefaultIncrementValue<TProperty>(), cancellationToken);
        }

        public static int DecrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property) where TEntity : class
        {
            return query.DecrementBy(property, CreateDefaultIncrementValue<TProperty>());
        }

        public static Task<int> DecrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, CancellationToken cancellationToken = default) where TEntity : class
        {
            return query.DecrementByAsync(property, CreateDefaultIncrementValue<TProperty>(), cancellationToken);
        }

        public static int IncrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, Expression<Func<TEntity, bool>> predicate) where TEntity : class
        {
            ValidateFilterArguments(query, property, value, predicate);
            return query.Where(predicate).IncrementBy(property, value);
        }

        public static Task<int> IncrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) where TEntity : class
        {
            ValidateFilterArguments(query, property, value, predicate);
            return query.Where(predicate).IncrementByAsync(property, value, cancellationToken);
        }

        public static int DecrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, Expression<Func<TEntity, bool>> predicate) where TEntity : class
        {
            ValidateFilterArguments(query, property, value, predicate);
            return query.Where(predicate).DecrementBy(property, value);
        }

        public static Task<int> DecrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) where TEntity : class
        {
            ValidateFilterArguments(query, property, value, predicate);
            return query.Where(predicate).DecrementByAsync(property, value, cancellationToken);
        }

#if !NET10_0_OR_GREATER
        private static Expression<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>> BuildSettersExpression<TEntity, TProperty>(Expression<Func<TEntity, TProperty>> property, Expression<Func<TEntity, TProperty>> value)
        {
            ParameterExpression setters = Expression.Parameter(typeof(SetPropertyCalls<TEntity>), "setters");
            MethodInfo setProperty = typeof(SetPropertyCalls<TEntity>).GetMethods(BindingFlags.Public | BindingFlags.Instance).Single(method => method.Name == "SetProperty" && method.IsGenericMethodDefinition && method.GetParameters().Length == 2 && method.GetParameters()[0].ParameterType.IsGenericType && method.GetParameters()[0].ParameterType.GetGenericTypeDefinition() == typeof(Func<,>) && method.GetParameters()[1].ParameterType.IsGenericType && method.GetParameters()[1].ParameterType.GetGenericTypeDefinition() == typeof(Func<,>)).MakeGenericMethod(typeof(TProperty));
            MethodCallExpression body = Expression.Call(setters, setProperty, property, value);
            return Expression.Lambda<Func<SetPropertyCalls<TEntity>, SetPropertyCalls<TEntity>>>(body, setters);
        }
#endif

        private static TProperty CreateDefaultIncrementValue<TProperty>()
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

        private static void ValidateFilterArguments<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, Expression<Func<TEntity, bool>> predicate)
        {
            ValidateArguments(query, property, value);
            Utils.ArgumentNullExceptionOrContinue(predicate, nameof(predicate));
        }

        private static void ValidateArguments<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value)
        {
            Utils.ArgumentNullExceptionOrContinue(query, nameof(query));
            Utils.ArgumentNullExceptionOrContinue(property, nameof(property));
            Expression propertyBody = property.Body is UnaryExpression unary && unary.NodeType == ExpressionType.Convert ? unary.Operand : property.Body;
            if (!(propertyBody is MemberExpression member) || !(member.Member is PropertyInfo))
            {
                throw new ArgumentException("The selector must reference a numeric property.", nameof(property));
            }

            Type propertyType = Nullable.GetUnderlyingType(propertyBody.Type) ?? propertyBody.Type;
            if (!Utils.IsNumericType(propertyType))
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
    }
}
