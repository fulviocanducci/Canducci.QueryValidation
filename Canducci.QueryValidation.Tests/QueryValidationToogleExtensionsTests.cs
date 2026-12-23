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
    public sealed class QueryValidationToogleExtensionsTests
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
            await _context.Users.AddRangeAsync(new User { Id = 1, Email = "one@example.com", IsActive = true }, new User { Id = 2, Email = "two@example.com", IsActive = true }, new User { Id = 3, Email = "three@example.com", IsActive = false });
            await _context.SaveChangesAsync();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
            await _connection.DisposeAsync();
        }

        [Test]
        public void ToggleBy_TogglesBooleanPropertyInDatabase()
        {
            int affected = _context.Users.Where(x => x.Id == 1).ToggleBy(x => x.IsActive);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetIsActive(1), Is.False);
        }

        [Test]
        public async Task ToggleByAsync_TogglesBooleanPropertyInDatabase()
        {
            int affected = await _context.Users.Where(x => x.Id == 1).ToggleByAsync(x => x.IsActive);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(GetIsActive(1), Is.False);
        }

        [Test]
        public void ToggleBy_WithPredicate_UpdatesOnlyMatchingRows()
        {
            int affected = _context.Users.ToggleBy(x => x.IsActive, x => x.Id <= 2);
            Assert.That(affected, Is.EqualTo(2));
            Assert.That(GetIsActive(1), Is.False);
            Assert.That(GetIsActive(2), Is.False);
            Assert.That(GetIsActive(3), Is.False);
        }

        [Test]
        public async Task ToggleByAsync_WithPredicate_UpdatesOnlyMatchingRows()
        {
            int affected = await _context.Users.ToggleByAsync(x => x.IsActive, x => x.Id >= 2);
            Assert.That(affected, Is.EqualTo(2));
            Assert.That(GetIsActive(1), Is.True);
            Assert.That(GetIsActive(2), Is.False);
            Assert.That(GetIsActive(3), Is.True);
        }

        [Test]
        public void ToggleBy_WhenPredicateMatchesNothing_ReturnsZero()
        {
            int affected = _context.Users.ToggleBy(x => x.IsActive, x => x.Id == 999);
            Assert.That(affected, Is.Zero);
            Assert.That(GetIsActive(1), Is.True);
        }

        [Test]
        public void ToggleBy_DoesNotSynchronizeTrackedEntities()
        {
            User tracked = _context.Users.Single(x => x.Id == 1);
            int affected = _context.Users.Where(x => x.Id == 1).ToggleBy(x => x.IsActive);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(tracked.IsActive, Is.True);
            Assert.That(GetIsActive(1), Is.False);
        }

        [Test]
        public void ToggleBy_WithNonBooleanProperty_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _context.Users.ToggleBy(x => x.Email == "one@example.com"));
        }

        [Test]
        public void ToggleBy_WithNonPropertyExpression_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _context.Users.ToggleBy(x => x.IsActive == true));
        }

        [Test]
        public void ToggleBy_WithNullProperty_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _context.Users.ToggleBy(null!));
        }

        [Test]
        public void ToggleBy_WithNullPredicate_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _context.Users.ToggleBy(x => x.IsActive, null!));
        }

        [Test]
        public void ToggleBy_WithNullQuery_ThrowsArgumentNullException()
        {
            IQueryable<User> query = null!;
            Assert.Throws<ArgumentNullException>(() => query.ToggleBy(x => x.IsActive));
        }

        [Test]
        public void ToggleByAsync_WithCanceledToken_ThrowsOperationCanceledException()
        {
            CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();
            Assert.CatchAsync<OperationCanceledException>(async () => await _context.Users.ToggleByAsync(x => x.IsActive, source.Token));
        }

        private bool GetIsActive(int id)
        {
            return _context.Users.AsNoTracking().Where(x => x.Id == id).Select(x => x.IsActive).Single();
        }
    }
}
