using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Canducci.QueryValidation.Extensions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NUnit.Framework;

namespace Canducci.QueryValidation.Tests
{
    [TestFixture]
    public sealed class QueryValidationSqlGenerationTests
    {
        private SqliteConnection _connection = null!;
        private TestDbContext _context = null!;
        private SqlCommandCaptureInterceptor _interceptor = null!;

        [SetUp]
        public async Task SetUp()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            await _connection.OpenAsync();
            _interceptor = new SqlCommandCaptureInterceptor();
            DbContextOptions<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>()
                .UseSqlite(_connection)
                .AddInterceptors(_interceptor)
                .Options;
            _context = new TestDbContext(options);
            await _context.Database.EnsureCreatedAsync();
            await _context.Users.AddAsync(new User
            {
                Id = 1,
                Email = "sql-test@example.com",
                Score = 10,
                IsActive = true,
                IntegerValue = 4
            });
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();
            _interceptor.Clear();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
            await _connection.DisposeAsync();
        }

        [Test]
        public void IncrementBy_GeneratesAndExecutesUpdateSql_WithoutTracking()
        {
            int affected = _context.Users.Where(x => x.Id == 1).IncrementBy(x => x.Score);
            AssertSqlUpdate(affected, "Score", "+");
        }

        [Test]
        public async Task IncrementByAsync_GeneratesAndExecutesUpdateSql_WithoutTracking()
        {
            int affected = await _context.Users.Where(x => x.Id == 1).IncrementByAsync(x => x.Score);
            AssertSqlUpdate(affected, "Score", "+");
        }

        [Test]
        public void DecrementBy_GeneratesAndExecutesUpdateSql_WithoutTracking()
        {
            int affected = _context.Users.Where(x => x.Id == 1).DecrementBy(x => x.Score);
            AssertSqlUpdate(affected, "Score", "-");
        }

        [Test]
        public async Task DecrementByAsync_GeneratesAndExecutesUpdateSql_WithoutTracking()
        {
            int affected = await _context.Users.Where(x => x.Id == 1).DecrementByAsync(x => x.Score);
            AssertSqlUpdate(affected, "Score", "-");
        }

        [Test]
        public void ToggleBy_GeneratesAndExecutesUpdateSql_WithoutTracking()
        {
            int affected = _context.Users.Where(x => x.Id == 1).ToggleBy(x => x.IsActive);
            AssertSqlUpdate(affected, "IsActive", "NOT");
        }

        [Test]
        public async Task ToggleByAsync_GeneratesAndExecutesUpdateSql_WithoutTracking()
        {
            int affected = await _context.Users.Where(x => x.Id == 1).ToggleByAsync(x => x.IsActive);
            AssertSqlUpdate(affected, "IsActive", "NOT");
        }

        [Test]
        public void MultiplyBy_GeneratesAndExecutesUpdateSql_WithoutTracking()
        {
            int affected = _context.Users.Where(x => x.Id == 1).MultiplyBy(x => x.IntegerValue, 3);
            AssertSqlUpdate(affected, "IntegerValue", "*");
        }

        [Test]
        public async Task MultiplyByAsync_GeneratesAndExecutesUpdateSql_WithoutTracking()
        {
            int affected = await _context.Users.Where(x => x.Id == 1).MultiplyByAsync(x => x.IntegerValue, 3);
            AssertSqlUpdate(affected, "IntegerValue", "*");
        }

        private void AssertSqlUpdate(int affected, string propertyName, string operation)
        {
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(_context.ChangeTracker.Entries(), Is.Empty, "The extension must not materialize or track entities.");
            Assert.That(_interceptor.Commands, Has.Count.EqualTo(1), "Exactly one database command must be executed.");
            string sql = _interceptor.Commands.Single();
            Assert.That(sql, Does.Contain("UPDATE").IgnoreCase);
            Assert.That(sql, Does.Contain(propertyName).IgnoreCase);
            Assert.That(sql, Does.Contain(operation).IgnoreCase);
            Assert.That(sql, Does.Contain("WHERE").IgnoreCase);
            Assert.That(sql, Does.Not.Contain("SELECT").IgnoreCase, "The update must not issue a SELECT to load entities.");
        }
    }

    internal sealed class SqlCommandCaptureInterceptor : DbCommandInterceptor
    {
        private readonly List<string> _commands = new List<string>();

        internal IReadOnlyList<string> Commands => _commands;

        internal void Clear()
        {
            _commands.Clear();
        }

        public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        {
            _commands.Add(command.CommandText);
            return base.NonQueryExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            _commands.Add(command.CommandText);
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            _commands.Add(command.CommandText);
            return base.ReaderExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            _commands.Add(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
        {
            _commands.Add(command.CommandText);
            return base.ScalarExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
        {
            _commands.Add(command.CommandText);
            return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
