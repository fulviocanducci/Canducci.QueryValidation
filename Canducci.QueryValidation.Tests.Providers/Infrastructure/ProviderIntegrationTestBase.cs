using System;
using System.Linq;
using System.Threading.Tasks;
using Canducci.QueryValidation.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace Canducci.QueryValidation.Tests.Providers.Infrastructure
{
    public abstract class ProviderIntegrationTestBase
    {
        private TestDbContext _context = null!;

        protected string ConnectionString { get; set; } = string.Empty;
        protected SqlCaptureLogger SqlLogger { get; } = new SqlCaptureLogger();

        protected abstract Task StartDatabaseAsync();
        protected abstract Task StopDatabaseAsync();
        protected abstract void ConfigureProvider(DbContextOptionsBuilder<TestDbContext> options, string connectionString);

        [OneTimeSetUp]
        public async Task StartContainer()
        {
            await StartDatabaseAsync();
        }

        [SetUp]
        public async Task SetUp()
        {
            DbContextOptionsBuilder<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>();
            ConfigureProvider(options, ConnectionString);
            options.LogTo(SqlLogger.Capture, LogLevel.Information);

            _context = new TestDbContext(options.Options);
            await _context.Database.EnsureDeletedAsync();
            await _context.Database.EnsureCreatedAsync();
            await _context.Scores.AddRangeAsync(
                new Score { Id = 1, ScoreValue = 10 },
                new Score { Id = 2, ScoreValue = 20 });
            await _context.SaveChangesAsync();
            SqlLogger.Clear();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
        }

        [OneTimeTearDown]
        public async Task StopContainer()
        {
            await StopDatabaseAsync();
        }

        [Test]
        public async Task IncrementByAsync_GeneratesUpdateSqlAndUpdatesValue()
        {
            int affected = await _context.Scores
                .Where(x => x.Id == 1)
                .IncrementByAsync(x => x.ScoreValue, 1);

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(await GetScoreAsync(1), Is.EqualTo(11));
            AssertGeneratedSql("+");
        }

        [Test]
        public async Task DecrementByAsync_GeneratesUpdateSqlAndUpdatesValue()
        {
            int affected = await _context.Scores
                .Where(x => x.Id == 1)
                .DecrementByAsync(x => x.ScoreValue, 1);

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(await GetScoreAsync(1), Is.EqualTo(9));
            AssertGeneratedSql("-");
        }

        [Test]
        public async Task IncrementByAsync_WithPredicate_GeneratesWhereClauseAndUpdatesOnlyMatchingRows()
        {
            int affected = await _context.Scores
                .IncrementByAsync(x => x.ScoreValue, 5, x => x.Id == 2);

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(await GetScoreAsync(1), Is.EqualTo(10));
            Assert.That(await GetScoreAsync(2), Is.EqualTo(25));
            AssertGeneratedSql("+");
        }

        private async Task<int> GetScoreAsync(int id)
        {
            return await _context.Scores
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => x.ScoreValue)
                .SingleAsync();
        }

        private void AssertGeneratedSql(string operation)
        {
            string sql = SqlLogger.Commands;

            Assert.That(sql, Does.Contain("UPDATE").IgnoreCase);
            Assert.That(sql, Does.Contain("ScoreValue").IgnoreCase);
            Assert.That(sql, Does.Contain(operation));
            Assert.That(sql, Does.Contain("WHERE").IgnoreCase);
        }
    }
}
