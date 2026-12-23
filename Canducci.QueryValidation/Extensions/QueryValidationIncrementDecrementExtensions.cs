using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace Canducci.QueryValidation.Extensions
{
    public static class QueryValidationIncrementDecrementExtensions
    {
        public static int IncrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = Utils.BuildBinaryUpdateExpression(property, value, ExpressionType.Add);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdate(setters => setters.SetProperty(property, update));
#else
            return query.ExecuteUpdate(Utils.BuildSettersExpression(property, update));
#endif
        }

        public static Task<int> IncrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, CancellationToken cancellationToken = default) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = Utils.BuildBinaryUpdateExpression(property, value, ExpressionType.Add);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdateAsync(setters => setters.SetProperty(property, update), cancellationToken);
#else
            return query.ExecuteUpdateAsync(Utils.BuildSettersExpression(property, update), cancellationToken);
#endif
        }

        public static int DecrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = Utils.BuildBinaryUpdateExpression(property, value, ExpressionType.Subtract);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdate(setters => setters.SetProperty(property, update));
#else
            return query.ExecuteUpdate(Utils.BuildSettersExpression(property, update));
#endif
        }

        public static Task<int> DecrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, CancellationToken cancellationToken = default) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = Utils.BuildBinaryUpdateExpression(property, value, ExpressionType.Subtract);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdateAsync(setters => setters.SetProperty(property, update), cancellationToken);
#else
            return query.ExecuteUpdateAsync(Utils.BuildSettersExpression(property, update), cancellationToken);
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
            Utils.ValidateNumericArguments(query, property, value);
            Utils.ValidatePredicate(predicate);
        }
    }
}
