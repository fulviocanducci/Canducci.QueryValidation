using System;
using System.Threading.Tasks;
using Canducci.QueryValidation.Tests.Providers.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Testcontainers.MySql;

namespace Canducci.QueryValidation.Tests.Providers.MySql
{
    [TestFixture]
    public sealed class MySqlIntegrationTests : ProviderIntegrationTestBase
    {
        private MySqlContainer _container = null!;

        protected override async Task StartDatabaseAsync()
        {
            _container = new MySqlBuilder()
                .WithImage("mysql:8.4")
                .WithDatabase("queryvalidation")
                .WithUsername("queryvalidation")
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
            options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 4, 0)));
        }
    }
}
