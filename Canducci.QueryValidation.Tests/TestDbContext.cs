using Microsoft.EntityFrameworkCore;

namespace Canducci.QueryValidation.Tests
{
    public sealed class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
    }

    public sealed class User
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public int Score { get; set; }
        public int? NullableScore { get; set; }
        public bool IsActive { get; set; }
        public int IntegerValue { get; set; }
        public long LongValue { get; set; }
        public int? NullableIntegerValue { get; set; }
        public decimal DecimalValue { get; set; }
        public float FloatValue { get; set; }
        public double DoubleValue { get; set; }
    }
}
