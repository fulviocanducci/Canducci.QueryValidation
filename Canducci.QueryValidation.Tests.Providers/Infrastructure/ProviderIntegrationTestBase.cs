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
            await _context.Database.EnsureCreatedAsync();
            await _context.Scores.ExecuteDeleteAsync();
            await _context.Scores.AddRangeAsync(
                new Score { Id = 1, ScoreValue = 10, IsActive = true, LongValue = 5, DecimalValue = 2.5m, FloatValue = 1.5f, DoubleValue = 3.5d },
                new Score { Id = 2, ScoreValue = 20, IsActive = true, LongValue = 5, DecimalValue = 2.5m, FloatValue = 1.5f, DoubleValue = 3.5d });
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


        [Test]
        public async Task ToggleByAsync_GeneratesUpdateSqlAndInvertsBooleanValue()
        {
            int affected = await _context.Scores
                .Where(x => x.Id == 1)
                .ToggleByAsync(x => x.IsActive);

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(await GetActiveAsync(1), Is.False);
            AssertGeneratedSql(propertyName: "IsActive");
        }

        [Test]
        public async Task MultiplyByAsync_GeneratesUpdateSqlAndMultipliesIntegerValue()
        {
            int affected = await _context.Scores
                .Where(x => x.Id == 1)
                .MultiplyByAsync(x => x.ScoreValue, 3);

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(await GetScoreAsync(1), Is.EqualTo(30));
            AssertGeneratedSql("*");
        }

        [Test]
        public async Task MultiplyByAsync_SupportsLongDecimalFloatAndDoubleAcrossProviders()
        {
            int longAffected = await _context.Scores.Where(x => x.Id == 1).MultiplyByAsync(x => x.LongValue, 2L);
            int decimalAffected = await _context.Scores.Where(x => x.Id == 1).MultiplyByAsync(x => x.DecimalValue, 2m);
            int floatAffected = await _context.Scores.Where(x => x.Id == 1).MultiplyByAsync(x => x.FloatValue, 2f);
            int doubleAffected = await _context.Scores.Where(x => x.Id == 1).MultiplyByAsync(x => x.DoubleValue, 2d);

            Assert.That(longAffected, Is.EqualTo(1));
            Assert.That(decimalAffected, Is.EqualTo(1));
            Assert.That(floatAffected, Is.EqualTo(1));
            Assert.That(doubleAffected, Is.EqualTo(1));
            Assert.That(await GetLongValueAsync(1), Is.EqualTo(10L));
            Assert.That(await GetDecimalValueAsync(1), Is.EqualTo(5m));
            Assert.That(await GetFloatValueAsync(1), Is.EqualTo(3f));
            Assert.That(await GetDoubleValueAsync(1), Is.EqualTo(7d));
            AssertGeneratedSql("*", "DoubleValue");
        }

        private async Task<int> GetScoreAsync(int id)
        {
            return await _context.Scores
                .AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => x.ScoreValue)
                .SingleAsync();
        }


        private async Task<bool> GetActiveAsync(int id)
        {
            return await _context.Scores.AsNoTracking().Where(x => x.Id == id).Select(x => x.IsActive).SingleAsync();
        }

        private async Task<long> GetLongValueAsync(int id)
        {
            return await _context.Scores.AsNoTracking().Where(x => x.Id == id).Select(x => x.LongValue).SingleAsync();
        }

        private async Task<decimal> GetDecimalValueAsync(int id)
        {
            return await _context.Scores.AsNoTracking().Where(x => x.Id == id).Select(x => x.DecimalValue).SingleAsync();
        }

        private async Task<float> GetFloatValueAsync(int id)
        {
            return await _context.Scores.AsNoTracking().Where(x => x.Id == id).Select(x => x.FloatValue).SingleAsync();
        }

        private async Task<double> GetDoubleValueAsync(int id)
        {
            return await _context.Scores.AsNoTracking().Where(x => x.Id == id).Select(x => x.DoubleValue).SingleAsync();
        }

        private void AssertGeneratedSql(string? operation = null, string propertyName = "ScoreValue")
        {
            string sql = SqlLogger.Commands;

            Assert.That(sql, Does.Contain("UPDATE").IgnoreCase);
            Assert.That(sql, Does.Contain(propertyName).IgnoreCase);
            if (operation != null)
            {
                Assert.That(sql, Does.Contain(operation));
            }
            Assert.That(sql, Does.Contain("WHERE").IgnoreCase);
        }
    }
}
