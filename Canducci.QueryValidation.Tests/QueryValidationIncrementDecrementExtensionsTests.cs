using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Canducci.QueryValidation.Extensions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace Canducci.QueryValidation.Tests
{
    [TestFixture]
    public sealed class QueryValidationIncrementDecrementExtensionsTests
    {
        private SqliteConnection _connection = null!;
        private TestDbContext _context = null!;

        [SetUp]
        public async Task SetUp()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            await _connection.OpenAsync();
            DbContextOptions<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>()
                .UseSqlite(_connection)
                .LogTo(message => TestContext.Progress.WriteLine(message), LogLevel.Information)
                .EnableSensitiveDataLogging()
                .Options;
            _context = new TestDbContext(options);
            await _context.Database.EnsureCreatedAsync();
            await _context.Users.AddRangeAsync(new User { Id = 1, Email = "one@example.com", Score = 10, NullableScore = 10, IsActive = true, IntegerValue = 4, LongValue = 5, NullableIntegerValue = 6, DecimalValue = 2.5m, FloatValue = 1.5f, DoubleValue = 3.5d }, new User { Id = 2, Email = "two@example.com", Score = 20, NullableScore = 20, IsActive = true, IntegerValue = 4, LongValue = 5, NullableIntegerValue = 6, DecimalValue = 2.5m, FloatValue = 1.5f, DoubleValue = 3.5d }, new User { Id = 3, Email = "three@example.com", Score = 30, NullableScore = 30, IsActive = true, IntegerValue = 4, LongValue = 5, NullableIntegerValue = 6, DecimalValue = 2.5m, FloatValue = 1.5f, DoubleValue = 3.5d });
            await _context.SaveChangesAsync();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
            await _connection.DisposeAsync();
        }

        [Test]
        public void IncrementBy_WithoutValue_IncrementsByOne()
        {
            int affected = _context.Users.Where(x => x.Id == 1).IncrementBy(x => x.Score);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetScore(1), Is.EqualTo(11));
        }

        [Test]
        public async Task IncrementByAsync_WithoutValue_IncrementsByOne()
        {
            int affected = await _context.Users.Where(x => x.Id == 1).IncrementByAsync(x => x.Score);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetScore(1), Is.EqualTo(11));
        }

        [Test]
        public void DecrementBy_WithoutValue_DecrementsByOne()
        {
            int affected = _context.Users.Where(x => x.Id == 1).DecrementBy(x => x.Score);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetScore(1), Is.EqualTo(9));
        }

        [Test]
        public async Task DecrementByAsync_WithoutValue_DecrementsByOne()
        {
            int affected = await _context.Users.Where(x => x.Id == 1).DecrementByAsync(x => x.Score);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetScore(1), Is.EqualTo(9));
        }

        [Test]
        public void IncrementBy_WithPredicate_UpdatesOnlyMatchingRows()
        {
            int affected = _context.Users.IncrementBy(x => x.Score, 10, x => x.Id == 1);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetScore(1), Is.EqualTo(20));
            Assert.That(GetScore(2), Is.EqualTo(20));
            Assert.That(GetScore(3), Is.EqualTo(30));
        }

        [Test]
        public async Task IncrementByAsync_WithPredicate_UpdatesOnlyMatchingRows()
        {
            int affected = await _context.Users.IncrementByAsync(x => x.Score, 10, x => x.Id <= 2);
            Assert.That(affected, Is.EqualTo(2));
            Assert.That(GetScore(1), Is.EqualTo(20));
            Assert.That(GetScore(2), Is.EqualTo(30));
            Assert.That(GetScore(3), Is.EqualTo(30));
        }

        [Test]
        public void DecrementBy_WithPredicate_UpdatesOnlyMatchingRows()
        {
            int affected = _context.Users.DecrementBy(x => x.Score, 5, x => x.Id != 2);
            Assert.That(affected, Is.EqualTo(2));
            Assert.That(GetScore(1), Is.EqualTo(5));
            Assert.That(GetScore(2), Is.EqualTo(20));
            Assert.That(GetScore(3), Is.EqualTo(25));
        }

        [Test]
        public async Task DecrementByAsync_WithPredicate_UpdatesOnlyMatchingRows()
        {
            int affected = await _context.Users.DecrementByAsync(x => x.Score, 5, x => x.Score >= 20);
            Assert.That(affected, Is.EqualTo(2));
            Assert.That(GetScore(1), Is.EqualTo(10));
            Assert.That(GetScore(2), Is.EqualTo(15));
            Assert.That(GetScore(3), Is.EqualTo(25));
        }

        [Test]
        public void IncrementBy_WithPredicateThatMatchesNothing_ReturnsZero()
        {
            int affected = _context.Users.IncrementBy(x => x.Score, 10, x => x.Id == 999);
            Assert.That(affected, Is.Zero);
            Assert.That(GetScore(1), Is.EqualTo(10));
        }

        [Test]
        public async Task IncrementByAsync_WithZeroValue_DoesNotChangeValues()
        {
            int affected = await _context.Users.IncrementByAsync(x => x.Score, 0, x => x.Id == 1);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetScore(1), Is.EqualTo(10));
        }

        [Test]
        public void DecrementBy_WithNegativeValue_IncreasesValue()
        {
            int affected = _context.Users.DecrementBy(x => x.Score, -5, x => x.Id == 1);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetScore(1), Is.EqualTo(15));
        }

        [Test]
        public void IncrementBy_WithNullPredicate_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _context.Users.IncrementBy(x => x.Score, 1, null!));
        }

        [Test]
        public void IncrementBy_WithNullProperty_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _context.Users.IncrementBy<User, int>(null!, 1, x => true));
        }

        [Test]
        public void IncrementBy_WithNonNumericProperty_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _context.Users.IncrementBy(x => x.Email, "x", x => x.Id == 1));
        }

        [Test]
        public void IncrementBy_WithNonPropertyExpression_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _context.Users.IncrementBy(x => x.Score + 1, 1, x => x.Id == 1));
        }

        [Test]
        public void IncrementBy_WithNullValue_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _context.Users.IncrementBy<User, int?>(x => x.NullableScore, null, x => x.Id == 1));
        }

        [Test]
        public void DecrementBy_WithNullQuery_ThrowsArgumentNullException()
        {
            IQueryable<User> query = null!;
            Assert.Throws<ArgumentNullException>(() => query.DecrementBy(x => x.Score, 1, x => x.Id == 1));
        }

        [Test]
        public void IncrementByAsync_WithCanceledToken_ThrowsOperationCanceledException()
        {
            CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();
            Assert.CatchAsync<OperationCanceledException>(async () => await _context.Users.IncrementByAsync(x => x.Score, 1, x => x.Id == 1, source.Token));
        }

        private int GetScore(int id)
        {
            return _context.Users.AsNoTracking().Where(x => x.Id == id).Select(x => x.Score).Single();
        }
    }
}
