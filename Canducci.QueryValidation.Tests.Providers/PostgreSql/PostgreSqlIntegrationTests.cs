using System.Threading.Tasks;
using Canducci.QueryValidation.Tests.Providers.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.PostgreSql;

namespace Canducci.QueryValidation.Tests.Providers.PostgreSql
{
    [TestFixture]
    public sealed class PostgreSqlIntegrationTests : ProviderIntegrationTestBase
    {
        private PostgreSqlContainer _container = null!;

        protected override async Task StartDatabaseAsync()
        {
            _container = new PostgreSqlBuilder()
                .WithDatabase("queryvalidation")
                .WithUsername("postgres")
                .WithPassword("postgres")
                .Build();

            await _container.StartAsync();
            ConnectionString = _container.GetConnectionString();
        }

        protected override async Task StopDatabaseAsync()
        {
            await _container.DisposeAsync();
        }

        protected override void ConfigureProvider(DbContextOptionsBuilder<TestDbContext> options, string connectionString)
        {
            options.UseNpgsql(connectionString);
        }
    }
}
