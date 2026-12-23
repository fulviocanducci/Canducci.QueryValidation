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
            return Utils.ExecuteUpdate(query, property, update);
        }

        public static Task<int> IncrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, CancellationToken cancellationToken = default) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = Utils.BuildBinaryUpdateExpression(property, value, ExpressionType.Add);
            return Utils.ExecuteUpdateAsync(query, property, update, cancellationToken);
        }

        public static int DecrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = Utils.BuildBinaryUpdateExpression(property, value, ExpressionType.Subtract);
            return Utils.ExecuteUpdate(query, property, update);
        }

        public static Task<int> DecrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, CancellationToken cancellationToken = default) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = Utils.BuildBinaryUpdateExpression(property, value, ExpressionType.Subtract);
            return Utils.ExecuteUpdateAsync(query, property, update, cancellationToken);
        }

        public static int IncrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property) where TEntity : class
        {
            return query.IncrementBy(property, Utils.CreateNumericOne<TProperty>());
        }

        public static Task<int> IncrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, CancellationToken cancellationToken = default) where TEntity : class
        {
            return query.IncrementByAsync(property, Utils.CreateNumericOne<TProperty>(), cancellationToken);
        }

        public static int DecrementBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property) where TEntity : class
        {
            return query.DecrementBy(property, Utils.CreateNumericOne<TProperty>());
        }

        public static Task<int> DecrementByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, CancellationToken cancellationToken = default) where TEntity : class
        {
            return query.DecrementByAsync(property, Utils.CreateNumericOne<TProperty>(), cancellationToken);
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

        private static void ValidateFilterArguments<TEntity, TProperty>(IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, Expression<Func<TEntity, bool>> predicate)
        {
            Utils.ValidateNumericArguments(query, property, value);
            Utils.ValidatePredicate(predicate);
        }
    }
}
