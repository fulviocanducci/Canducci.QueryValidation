using System.Threading.Tasks;
using Canducci.QueryValidation.Extensions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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
    }
}
