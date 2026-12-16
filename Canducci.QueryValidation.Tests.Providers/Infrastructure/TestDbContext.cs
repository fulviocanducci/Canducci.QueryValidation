using Microsoft.EntityFrameworkCore;

namespace Canducci.QueryValidation.Tests.Providers.Infrastructure
{
    public sealed class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
        {
        }

        public DbSet<Score> Scores => Set<Score>();
    }

    public sealed class Score
    {
        public int Id { get; set; }
        public int ScoreValue { get; set; }
    }
}
