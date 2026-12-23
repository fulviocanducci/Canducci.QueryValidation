using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Canducci.QueryValidation.Extensions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Canducci.QueryValidation.Tests
{
    [TestFixture]
    public sealed class QueryValidationMultiplyByExtensionsTests
    {
        private SqliteConnection _connection = null!;
        private TestDbContext _context = null!;

        [SetUp]
        public async Task SetUp()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            await _connection.OpenAsync();
            DbContextOptions<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>().UseSqlite(_connection).Options;
            _context = new TestDbContext(options);
            await _context.Database.EnsureCreatedAsync();
            await _context.Users.AddRangeAsync(new User { Id = 1, Email = "one@example.com", ByteValue = 2, SByteValue = 2, ShortValue = 2, UShortValue = 2, UIntValue = 2, ULongValue = 2, IntegerValue = 4, LongValue = 5, NullableIntegerValue = 6, DecimalValue = 2.5m, FloatValue = 1.5f, DoubleValue = 3.5d }, new User { Id = 2, Email = "two@example.com", IntegerValue = 4, LongValue = 5, NullableIntegerValue = 6, DecimalValue = 2.5m, FloatValue = 1.5f, DoubleValue = 3.5d }, new User { Id = 3, Email = "three@example.com", IntegerValue = 4, LongValue = 5, NullableIntegerValue = 6, DecimalValue = 2.5m, FloatValue = 1.5f, DoubleValue = 3.5d });
            await _context.SaveChangesAsync();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
            await _connection.DisposeAsync();
        }


        [Test]
        public void MultiplyBy_SupportsByteProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.ByteValue, (byte)3);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.ByteValue, 1), Is.EqualTo((byte)6));
        }

        [Test]
        public void MultiplyBy_SupportsSByteProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.SByteValue, (sbyte)3);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.SByteValue, 1), Is.EqualTo((sbyte)6));
        }

        [Test]
        public void MultiplyBy_SupportsShortProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.ShortValue, (short)3);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.ShortValue, 1), Is.EqualTo((short)6));
        }

        [Test]
        public void MultiplyBy_SupportsUShortProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.UShortValue, (ushort)3);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.UShortValue, 1), Is.EqualTo((ushort)6));
        }

        [Test]
        public void MultiplyBy_SupportsUIntProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.UIntValue, 3U);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.UIntValue, 1), Is.EqualTo(6U));
        }

        [Test]
        public void MultiplyBy_SupportsULongProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.ULongValue, 3UL);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.ULongValue, 1), Is.EqualTo(6UL));
        }

        [Test]
        public void MultiplyBy_MultipliesIntegerPropertyInDatabase()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.IntegerValue, 3);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.IntegerValue, 1), Is.EqualTo(12));
        }

        [Test]
        public async Task MultiplyByAsync_MultipliesIntegerPropertyInDatabase()
        {
            int affected = await _context.Users.Where(x => x.Id == 1).MultiplyByAsync(x => x.IntegerValue, 3);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.IntegerValue, 1), Is.EqualTo(12));
        }

        [Test]
        public void MultiplyBy_SupportsLongProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.LongValue, 2L);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.LongValue, 1), Is.EqualTo(10L));
        }

        [Test]
        public void MultiplyBy_SupportsNullableIntegerProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.NullableIntegerValue, 2);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.NullableIntegerValue, 1), Is.EqualTo(12));
        }

        [Test]
        public void MultiplyBy_SupportsDecimalProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.DecimalValue, 2m);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.DecimalValue, 1), Is.EqualTo(5m));
        }

        [Test]
        public void MultiplyBy_SupportsFloatProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.FloatValue, 2f);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.FloatValue, 1), Is.EqualTo(3f));
        }

        [Test]
        public void MultiplyBy_SupportsDoubleProperties()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.DoubleValue, 2d);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.DoubleValue, 1), Is.EqualTo(7d));
        }

        [Test]
        public void MultiplyBy_WithPredicate_UpdatesOnlyMatchingRows()
        {
            int affected = _context.Users.MultiplyBy(x => x.IntegerValue, 2, x => x.Id <= 2);
            Assert.That(affected, Is.EqualTo(2));
            Assert.That(GetValue(x => x.IntegerValue, 1), Is.EqualTo(8));
            Assert.That(GetValue(x => x.IntegerValue, 2), Is.EqualTo(8));
            Assert.That(GetValue(x => x.IntegerValue, 3), Is.EqualTo(4));
        }

        [Test]
        public async Task MultiplyByAsync_WithPredicate_UpdatesOnlyMatchingRows()
        {
            int affected = await _context.Users.MultiplyByAsync(x => x.IntegerValue, 2, x => x.Id == 2);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.IntegerValue, 1), Is.EqualTo(4));
            Assert.That(GetValue(x => x.IntegerValue, 2), Is.EqualTo(8));
        }

        [Test]
        public void MultiplyBy_WithZeroFactor_SetsNumericValueToZero()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.IntegerValue, 0);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.IntegerValue, 1), Is.Zero);
        }

        [Test]
        public void MultiplyBy_WithNegativeFactor_ChangesSign()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.IntegerValue, -2);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetValue(x => x.IntegerValue, 1), Is.EqualTo(-8));
        }

        [Test]
        public void MultiplyBy_WhenPredicateMatchesNothing_ReturnsZero()
        {
            int affected = _context.Users.MultiplyBy(x => x.IntegerValue, 2, x => x.Id == 999);
            Assert.That(affected, Is.Zero);
            Assert.That(GetValue(x => x.IntegerValue, 1), Is.EqualTo(4));
        }

        [Test]
        public void MultiplyBy_WithNonNumericProperty_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _context.Users.MultiplyBy(x => x.Email, "x"));
        }

        [Test]
        public void MultiplyBy_WithNonPropertyExpression_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _context.Users.MultiplyBy(x => x.IntegerValue + 1, 2));
        }

        [Test]
        public void MultiplyBy_WithNullValue_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _context.Users.MultiplyBy<User, int?>(x => x.NullableIntegerValue, null));
        }

        [Test]
        public void MultiplyBy_WithNullProperty_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _context.Users.MultiplyBy<User, int>(null!, 2));
        }

        [Test]
        public void MultiplyBy_WithNullPredicate_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _context.Users.MultiplyBy(x => x.IntegerValue, 2, null!));
        }

        [Test]
        public void MultiplyBy_WithNullQuery_ThrowsArgumentNullException()
        {
            IQueryable<User> query = null!;
            Assert.Throws<ArgumentNullException>(() => query.MultiplyBy(x => x.IntegerValue, 2));
        }

        [Test]
        public void MultiplyByAsync_WithCanceledToken_ThrowsOperationCanceledException()
        {
            CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();
            Assert.CatchAsync<OperationCanceledException>(async () => await _context.Users.MultiplyByAsync(x => x.IntegerValue, 2, source.Token));
        }

        private TValue GetValue<TValue>(System.Linq.Expressions.Expression<Func<User, TValue>> property, int id)
        {
            return _context.Users.AsNoTracking().Where(x => x.Id == id).Select(property).Single();
        }
    }
}
