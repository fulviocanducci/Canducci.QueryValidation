using System.Linq.Expressions;
using Canducci.QueryValidation.Extensions;
using NUnit.Framework;

namespace Canducci.QueryValidation.Tests
{
    [TestFixture]
    public sealed class ParameterReplaceVisitorTests
    {
        [Test]
        public void VisitParameter_WhenParameterMatchesSource_ReplacesWithTarget()
        {
            ParameterExpression source = Expression.Parameter(typeof(int), "source");
            ParameterExpression target = Expression.Parameter(typeof(int), "target");
            ParameterReplaceVisitor visitor = new ParameterReplaceVisitor(source, target);

            Expression result = visitor.Visit(source);

            Assert.That(result, Is.SameAs(target));
        }

        [Test]
        public void VisitParameter_WhenParameterDoesNotMatchSource_KeepsOriginalParameter()
        {
            ParameterExpression source = Expression.Parameter(typeof(int), "source");
            ParameterExpression other = Expression.Parameter(typeof(int), "other");
            ParameterExpression target = Expression.Parameter(typeof(int), "target");
            ParameterReplaceVisitor visitor = new ParameterReplaceVisitor(source, target);

            Expression result = visitor.Visit(other);

            Assert.That(result, Is.SameAs(other));
        }
    }
}
