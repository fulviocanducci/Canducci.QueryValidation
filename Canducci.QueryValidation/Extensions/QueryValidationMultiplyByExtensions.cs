using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace Canducci.QueryValidation.Extensions
{
    public static class QueryValidationMultiplyByExtensions
    {
        public static int MultiplyBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = Utils.BuildBinaryUpdateExpression(property, value, ExpressionType.Multiply);
return Utils.ExecuteUpdate(query, property, update);
        }

        public static Task<int> MultiplyByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, CancellationToken cancellationToken = default) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Expression<Func<TEntity, TProperty>> update = Utils.BuildBinaryUpdateExpression(property, value, ExpressionType.Multiply);
return Utils.ExecuteUpdateAsync(query, property, update, cancellationToken);
        }

        public static int MultiplyBy<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, Expression<Func<TEntity, bool>> predicate) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Utils.ValidatePredicate(predicate);
            return query.Where(predicate).MultiplyBy(property, value);
        }

        public static Task<int> MultiplyByAsync<TEntity, TProperty>(this IQueryable<TEntity> query, Expression<Func<TEntity, TProperty>> property, TProperty value, Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) where TEntity : class
        {
            Utils.ValidateNumericArguments(query, property, value);
            Utils.ValidatePredicate(predicate);
            return query.Where(predicate).MultiplyByAsync(property, value, cancellationToken);
        }
    }
}
