using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace Canducci.QueryValidation.Extensions
{
    public static class QueryValidationToogleExtensions
    {
        public static int ToggleBy<TEntity>(this IQueryable<TEntity> query, Expression<Func<TEntity, bool>> property) where TEntity : class
        {
            Utils.ValidateBooleanProperty(query, property);
            Expression<Func<TEntity, bool>> update = Utils.BuildNotUpdateExpression(property);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdate(setters => setters.SetProperty(property, update));
#else
            return query.ExecuteUpdate(Utils.BuildSettersExpression(property, update));
#endif
        }

        public static Task<int> ToggleByAsync<TEntity>(this IQueryable<TEntity> query, Expression<Func<TEntity, bool>> property, CancellationToken cancellationToken = default) where TEntity : class
        {
            Utils.ValidateBooleanProperty(query, property);
            Expression<Func<TEntity, bool>> update = Utils.BuildNotUpdateExpression(property);
#if NET10_0_OR_GREATER
            return query.ExecuteUpdateAsync(setters => setters.SetProperty(property, update), cancellationToken);
#else
            return query.ExecuteUpdateAsync(Utils.BuildSettersExpression(property, update), cancellationToken);
#endif
        }

        public static int ToggleBy<TEntity>(this IQueryable<TEntity> query, Expression<Func<TEntity, bool>> property, Expression<Func<TEntity, bool>> predicate) where TEntity : class
        {
            Utils.ValidateBooleanProperty(query, property);
            Utils.ValidatePredicate(predicate);
            return query.Where(predicate).ToggleBy(property);
        }

        public static Task<int> ToggleByAsync<TEntity>(this IQueryable<TEntity> query, Expression<Func<TEntity, bool>> property, Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) where TEntity : class
        {
            Utils.ValidateBooleanProperty(query, property);
            Utils.ValidatePredicate(predicate);
            return query.Where(predicate).ToggleByAsync(property, cancellationToken);
        }
    }
}
