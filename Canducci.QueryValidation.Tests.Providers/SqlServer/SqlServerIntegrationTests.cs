using System.Threading.Tasks;
using Canducci.QueryValidation.Tests.Providers.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.MsSql;

namespace Canducci.QueryValidation.Tests.Providers.SqlServer
{
    [TestFixture]
    public sealed class SqlServerIntegrationTests : ProviderIntegrationTestBase
    {
        private MsSqlContainer _container = null!;

        protected override async Task StartDatabaseAsync()
        {
            _container = new MsSqlBuilder()
                .WithPassword("Str0ng_Passw0rd!")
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
            options.UseSqlServer(connectionString);
        }
    }
}
