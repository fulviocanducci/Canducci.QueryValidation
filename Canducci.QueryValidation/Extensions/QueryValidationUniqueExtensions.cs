using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace Canducci.QueryValidation.Extensions
{
    public static class QueryValidationUniqueExtensions
    {
        public static bool IsUnique<TEntity, TValue, TId>(this IQueryable<TEntity> query, Expression<Func<TEntity, TValue>> property, TValue value, Expression<Func<TEntity, TId>> idProperty, TId id)
        {
            Utils.ArgumentNullExceptionOrContinue(query);
            Utils.ArgumentNullExceptionOrContinue(property);
            Utils.ArgumentNullExceptionOrContinue(idProperty);

            ParameterExpression parameter = Expression.Parameter(typeof(TEntity), "x");
            Expression propertyBody = ReplaceParameter(property.Body, property.Parameters[0], parameter);
            Expression idBody = ReplaceParameter(idProperty.Body, idProperty.Parameters[0], parameter);
            ConstantExpression valueExpression = Expression.Constant(value, propertyBody.Type);
            Expression predicate = Expression.Equal(propertyBody, valueExpression);

            if (!Equals(id, default(TId)))
            {
                ConstantExpression idExpression = Expression.Constant(id, idBody.Type);
                BinaryExpression idComparison = Expression.NotEqual(idBody, idExpression);
                predicate = Expression.AndAlso(predicate, idComparison);
            }

            Expression<Func<TEntity, bool>> lambda = Expression.Lambda<Func<TEntity, bool>>(predicate, parameter);

            return !query.Any(lambda);
        }

        private static Expression ReplaceParameter(Expression expression, ParameterExpression source, ParameterExpression target)
        {
            return new ParameterReplaceVisitor(source, target).Visit(expression);
        }

        public static async Task<bool> IsUniqueAsync<TEntity, TValue, TId>(this IQueryable<TEntity> query, Expression<Func<TEntity, TValue>> property, TValue value, Expression<Func<TEntity, TId>> idProperty, TId? id)
        {
            Utils.ArgumentNullExceptionOrContinue(query);
            Utils.ArgumentNullExceptionOrContinue(property);
            Utils.ArgumentNullExceptionOrContinue(idProperty);

            ParameterExpression parameter = Expression.Parameter(typeof(TEntity), "x");
            Expression propertyBody = new ParameterReplaceVisitor(property.Parameters[0], parameter).Visit(property.Body)!;
            Expression idBody = new ParameterReplaceVisitor(idProperty.Parameters[0], parameter).Visit(idProperty.Body)!;
            ConstantExpression valueExpression = Expression.Constant(value, propertyBody.Type);
            Expression predicate = Expression.Equal(propertyBody, valueExpression);

            if (!Utils.IsDefaultId(id))
            {
                var idValue = (object)id!;
                Expression idExpression;
                Type? underlyingType = Nullable.GetUnderlyingType(idBody.Type);
                if (underlyingType != null)
                {
                    idExpression = Expression.Convert(Expression.Constant(idValue, underlyingType), idBody.Type);
                }
                else
                {
                    idExpression = Expression.Constant(idValue, idBody.Type);
                }
                predicate = Expression.AndAlso(predicate, Expression.NotEqual(idBody, idExpression));
            }

            Expression<Func<TEntity, bool>> lambda = Expression.Lambda<Func<TEntity, bool>>(predicate, parameter);

            return !await query.AnyAsync(lambda).ConfigureAwait(false);
        }
    }
}