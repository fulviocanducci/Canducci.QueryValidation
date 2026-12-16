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
    public sealed class QueryValidationUniqueExtensionsTests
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
            await _context.Users.AddRangeAsync(
                new User { Id = 1, Email = "first@example.com" },
                new User { Id = 2, Email = "second@example.com" });
            await _context.SaveChangesAsync();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
            await _connection.DisposeAsync();
        }

        [Test]
        public void IsUnique_ReturnsTrue_WhenValueDoesNotExist()
        {
            bool result = _context.Users.IsUnique(x => x.Email, "new@example.com");

            Assert.That(result, Is.True);
        }

        [Test]
        public void IsUnique_ReturnsFalse_WhenValueAlreadyExists()
        {
            bool result = _context.Users.IsUnique(x => x.Email, "first@example.com");

            Assert.That(result, Is.False);
        }

        [Test]
        public void IsUnique_WithId_ReturnsTrue_WhenExistingValueBelongsToCurrentId()
        {
            bool result = _context.Users.IsUnique(x => x.Email, "first@example.com", x => x.Id, 1);

            Assert.That(result, Is.True);
        }

        [Test]
        public void IsUnique_WithId_ReturnsFalse_WhenValueBelongsToAnotherId()
        {
            bool result = _context.Users.IsUnique(x => x.Email, "first@example.com", x => x.Id, 2);

            Assert.That(result, Is.False);
        }

        [Test]
        public void IsUnique_WithDefaultId_ReturnsFalse_WhenValueAlreadyExists()
        {
            bool result = _context.Users.IsUnique(x => x.Email, "first@example.com", x => x.Id, 0);

            Assert.That(result, Is.False);
        }

        [Test]
        public void IsUnique_ThrowsArgumentNullException_WhenQueryIsNull()
        {
            IQueryable<User> query = null!;

            Assert.Throws<System.ArgumentNullException>(() => query.IsUnique(x => x.Email, "new@example.com"));
        }

        [Test]
        public void IsUnique_ThrowsArgumentNullException_WhenPropertyIsNull()
        {
            System.Linq.Expressions.Expression<System.Func<User, string>> property = null!;

            Assert.Throws<System.ArgumentNullException>(() => _context.Users.IsUnique(property, "new@example.com"));
        }

        [Test]
        public void IsUnique_WithId_ThrowsArgumentNullException_WhenIdPropertyIsNull()
        {
            System.Linq.Expressions.Expression<System.Func<User, int>> idProperty = null!;

            Assert.Throws<System.ArgumentNullException>(() => _context.Users.IsUnique(x => x.Email, "first@example.com", idProperty, 1));
        }

        [Test]
        public async Task IsUniqueAsync_ReturnsTrue_WhenValueDoesNotExist()
        {
            bool result = await _context.Users.IsUniqueAsync(x => x.Email, "new@example.com");

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task IsUniqueAsync_ReturnsFalse_WhenValueAlreadyExists()
        {
            bool result = await _context.Users.IsUniqueAsync(x => x.Email, "first@example.com");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task IsUniqueAsync_ReturnsTrue_WhenExistingValueBelongsToCurrentId()
        {
            bool result = await _context.Users.IsUniqueAsync(x => x.Email, "first@example.com", x => x.Id, 1);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task IsUniqueAsync_ReturnsFalse_WhenValueBelongsToAnotherId()
        {
            bool result = await _context.Users.IsUniqueAsync(x => x.Email, "first@example.com", x => x.Id, 2);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task IsUniqueAsync_ReturnsFalse_WhenIdIsNullAndValueExists()
        {
            int? id = null;
            bool result = await _context.Users.IsUniqueAsync(x => x.Email, "first@example.com", x => x.Id, id);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task IsUniqueAsync_ReturnsTrue_WhenIdIsNullAndValueDoesNotExist()
        {
            int? id = null;
            bool result = await _context.Users.IsUniqueAsync(x => x.Email, "new@example.com", x => x.Id, id);

            Assert.That(result, Is.True);
        }

        [Test]
        public void IsUniqueAsync_ThrowsOperationCanceledException_WhenTokenIsCanceled()
        {
            using CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();

            Assert.CatchAsync<System.OperationCanceledException>(async () =>
                await _context.Users.IsUniqueAsync(x => x.Email, "new@example.com", source.Token));
        }

        [Test]
        public void IsUniqueAsync_WithId_ThrowsOperationCanceledException_WhenTokenIsCanceled()
        {
            using CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();

            Assert.CatchAsync<System.OperationCanceledException>(async () =>
                await _context.Users.IsUniqueAsync(x => x.Email, "new@example.com", x => x.Id, 1, source.Token));
        }
        [Test]
        public void IncrementBy_UpdatesMatchingRows()
        {
            int affected = _context.Users
                .Where(x => x.Id == 1)
                .IncrementBy(x => x.Score, 5);

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(_context.Users.AsNoTracking().Single(x => x.Id == 1).Score, Is.EqualTo(5));
        }

        [Test]
        public async Task IncrementByAsync_UpdatesMatchingRows()
        {
            int affected = await _context.Users
                .Where(x => x.Id == 1)
                .IncrementByAsync(x => x.Score, 5);

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(await _context.Users.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Score).SingleAsync(), Is.EqualTo(5));
        }

        [Test]
        public void DecrementBy_UpdatesMatchingRows()
        {
            _context.Users.Where(x => x.Id == 1).IncrementBy(x => x.Score, 10);

            int affected = _context.Users
                .Where(x => x.Id == 1)
                .DecrementBy(x => x.Score, 3);

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(_context.Users.AsNoTracking().Single(x => x.Id == 1).Score, Is.EqualTo(7));
        }

        [Test]
        public async Task DecrementByAsync_UpdatesMatchingRows()
        {
            await _context.Users.Where(x => x.Id == 1).IncrementByAsync(x => x.Score, 10);

            int affected = await _context.Users
                .Where(x => x.Id == 1)
                .DecrementByAsync(x => x.Score, 3);

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(await _context.Users.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Score).SingleAsync(), Is.EqualTo(7));
        }

    }
}
