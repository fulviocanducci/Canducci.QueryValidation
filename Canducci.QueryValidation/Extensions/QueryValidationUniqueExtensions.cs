using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace Canducci.QueryValidation.Extensions
{
    public static class QueryValidationUniqueExtensions
    {
        public static bool IsUnique<TEntity, TValue>(this IQueryable<TEntity> query, Expression<Func<TEntity, TValue>> property, TValue value)
        {
            Utils.ArgumentNullExceptionOrContinue(query, nameof(query));
            Utils.ArgumentNullExceptionOrContinue(property, nameof(property));

            Expression<Func<TEntity, bool>> predicate = BuildPredicate(property, value);

            return !query.Any(predicate);
        }

        public static async Task<bool> IsUniqueAsync<TEntity, TValue>(this IQueryable<TEntity> query, Expression<Func<TEntity, TValue>> property, TValue value, CancellationToken cancellationToken = default)
        {
            Utils.ArgumentNullExceptionOrContinue(query, nameof(query));
            Utils.ArgumentNullExceptionOrContinue(property, nameof(property));

            Expression<Func<TEntity, bool>> predicate = BuildPredicate(property, value);

            return !await query.AnyAsync(predicate, cancellationToken).ConfigureAwait(false);
        }

        public static bool IsUnique<TEntity, TValue, TId>(this IQueryable<TEntity> query, Expression<Func<TEntity, TValue>> property, TValue value, Expression<Func<TEntity, TId>> idProperty, TId id)
        {
            Utils.ArgumentNullExceptionOrContinue(query, nameof(query));
            Utils.ArgumentNullExceptionOrContinue(property, nameof(property));
            Utils.ArgumentNullExceptionOrContinue(idProperty, nameof(idProperty));

            Expression<Func<TEntity, bool>> predicate = BuildPredicate(property, value, idProperty, id);

            return !query.Any(predicate);
        }

        public static async Task<bool> IsUniqueAsync<TEntity, TValue, TId>(this IQueryable<TEntity> query, Expression<Func<TEntity, TValue>> property, TValue value, Expression<Func<TEntity, TId>> idProperty, TId? id, CancellationToken cancellationToken = default)
        {
            Utils.ArgumentNullExceptionOrContinue(query, nameof(query));
            Utils.ArgumentNullExceptionOrContinue(property, nameof(property));
            Utils.ArgumentNullExceptionOrContinue(idProperty, nameof(idProperty));

            Expression<Func<TEntity, bool>> predicate = BuildPredicate(property, value, idProperty, id);

            return !await query.AnyAsync(predicate, cancellationToken).ConfigureAwait(false);
        }

        private static Expression<Func<TEntity, bool>> BuildPredicate<TEntity, TValue>(Expression<Func<TEntity, TValue>> property, TValue value)
        {
            ParameterExpression parameter = Expression.Parameter(typeof(TEntity), "x");

            Expression propertyBody = new ParameterReplaceVisitor(property.Parameters[0], parameter).Visit(property.Body);
            Expression valueExpression = Utils.CreateTypedConstant(value, propertyBody.Type);
            Expression predicate = Expression.Equal(propertyBody, valueExpression);

            return Expression.Lambda<Func<TEntity, bool>>(predicate, parameter);
        }

        private static Expression<Func<TEntity, bool>> BuildPredicate<TEntity, TValue, TId>(Expression<Func<TEntity, TValue>> property, TValue value, Expression<Func<TEntity, TId>> idProperty, TId? id)
        {
            ParameterExpression parameter = Expression.Parameter(typeof(TEntity), "x");

            Expression propertyBody = new ParameterReplaceVisitor(property.Parameters[0], parameter).Visit(property.Body);
            Expression idBody = new ParameterReplaceVisitor(idProperty.Parameters[0], parameter).Visit(idProperty.Body);
            Expression valueExpression = Utils.CreateTypedConstant(value, propertyBody.Type);
            Expression predicate = Expression.Equal(propertyBody, valueExpression);

            if (!Utils.IsDefaultId(id))
            {
                Expression idExpression = Utils.CreateTypedConstant(id, idBody.Type);
                predicate = Expression.AndAlso(predicate, Expression.NotEqual(idBody, idExpression));
            }

            return Expression.Lambda<Func<TEntity, bool>>(predicate, parameter);
        }
    }
}
