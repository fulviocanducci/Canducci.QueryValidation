using Microsoft.EntityFrameworkCore;

namespace Canducci.QueryValidation.Tests.Providers.Infrastructure
{
    public sealed class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
        {
        }

        public DbSet<Score> Scores => Set<Score>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Score>()
                .Property(x => x.Id)
                .ValueGeneratedNever();
        }
    }

    public sealed class Score
    {
        public int Id { get; set; }
        public int ScoreValue { get; set; }
        public bool IsActive { get; set; }
        public long LongValue { get; set; }
        public decimal DecimalValue { get; set; }
        public float FloatValue { get; set; }
        public double DoubleValue { get; set; }
    }
}
