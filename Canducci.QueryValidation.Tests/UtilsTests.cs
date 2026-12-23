using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Canducci.QueryValidation.Extensions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Canducci.QueryValidation.Tests
{
    [TestFixture]
    public sealed class UtilsTests
    {
        private SqliteConnection _connection = null!;
        private TestDbContext _context = null!;

        [SetUp]
        public async Task SetUp()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            await _connection.OpenAsync();
            DbContextOptions<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>().UseSqlite(_connection).Options;
            _context = new TestDbContext(options);
            await _context.Database.EnsureCreatedAsync();
            _context.Users.Add(new User { Id = 1, Email = "one@example.com", Score = 10, NullableScore = 10, IsActive = true });
            await _context.SaveChangesAsync();
            _context.ChangeTracker.Clear();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
            await _connection.DisposeAsync();
        }

        [Test]
        public void IsDefaultId_WithNullNullableValue_ReturnsTrue()
        {
            int? id = null;
            Assert.That(Utils.IsDefaultId(id), Is.True);
        }

        [Test]
        public void IsDefaultId_WithDefaultValueType_ReturnsTrue()
        {
            Assert.That(Utils.IsDefaultId(0), Is.True);
            Assert.That(Utils.IsDefaultId(Guid.Empty), Is.True);
        }

        [Test]
        public void IsDefaultId_WithNonDefaultValueType_ReturnsFalse()
        {
            Assert.That(Utils.IsDefaultId(10), Is.False);
            Assert.That(Utils.IsDefaultId(Guid.NewGuid()), Is.False);
            int? nullableId = 10;
            Assert.That(Utils.IsDefaultId(nullableId), Is.False);
        }

        [Test]
        public void IsDefaultId_WithNullableDefaultValue_ReturnsTrue()
        {
            int? nullableId = 0;
            Assert.That(Utils.IsDefaultId(nullableId), Is.True);
        }

        [Test]
        public void IsDefaultId_WithReferenceType_ReturnsFalseForNonNullValue()
        {
            Assert.That(Utils.IsDefaultId<string>("value"), Is.False);
        }

        [Test]
        public void IsDefaultId_WithNullReferenceType_ReturnsTrue()
        {
            Assert.That(Utils.IsDefaultId<string>(null), Is.True);
        }

        [TestCase(typeof(byte))]
        [TestCase(typeof(sbyte))]
        [TestCase(typeof(short))]
        [TestCase(typeof(ushort))]
        [TestCase(typeof(int))]
        [TestCase(typeof(uint))]
        [TestCase(typeof(long))]
        [TestCase(typeof(ulong))]
        [TestCase(typeof(float))]
        [TestCase(typeof(double))]
        [TestCase(typeof(decimal))]
        public void IsNumericType_WithNumericType_ReturnsTrue(Type type)
        {
            Assert.That(Utils.IsNumericType(type), Is.True);
        }

        [TestCase(typeof(bool))]
        [TestCase(typeof(char))]
        [TestCase(typeof(string))]
        [TestCase(typeof(DateTime))]
        [TestCase(typeof(Guid))]
        [TestCase(typeof(object))]
        [TestCase(typeof(TestEnum))]
        public void IsNumericType_WithNonNumericType_ReturnsFalse(Type type)
        {
            Assert.That(Utils.IsNumericType(type), Is.False);
        }

        [Test]
        public void IsNumericType_WithNullableNumericType_ReturnsFalse()
        {
            Assert.That(Utils.IsNumericType(typeof(int?)), Is.False);
        }

        [Test]
        public void CreateTypedConstant_WithAssignableValue_CreatesTypedConstant()
        {
            ConstantExpression expression = (ConstantExpression)Utils.CreateTypedConstant(10, typeof(int));
            Assert.That(expression.Value, Is.EqualTo(10));
            Assert.That(expression.Type, Is.EqualTo(typeof(int)));
        }

        [Test]
        public void CreateTypedConstant_WithNullableTarget_CreatesConvertExpression()
        {
            Expression expression = Utils.CreateTypedConstant(10, typeof(int?));
            Assert.That(expression.NodeType, Is.EqualTo(ExpressionType.Convert));
            Assert.That(expression.Type, Is.EqualTo(typeof(int?)));
            Assert.That(Expression.Lambda<Func<int?>>(expression).Compile()(), Is.EqualTo(10));
        }

        [Test]
        public void CreateTypedConstant_WithNullNullableTarget_CreatesNullConstant()
        {
            ConstantExpression expression = (ConstantExpression)Utils.CreateTypedConstant<int?>(null, typeof(int?));
            Assert.That(expression.Value, Is.Null);
            Assert.That(expression.Type, Is.EqualTo(typeof(int?)));
        }

        [Test]
        public void CreateTypedConstant_WithNullReferenceTarget_CreatesNullConstant()
        {
            ConstantExpression expression = (ConstantExpression)Utils.CreateTypedConstant<string>(null!, typeof(string));
            Assert.That(expression.Value, Is.Null);
            Assert.That(expression.Type, Is.EqualTo(typeof(string)));
        }

        [Test]
        public void CreateTypedConstant_WithNullNonNullableTarget_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.CreateTypedConstant<int?>(null, typeof(int)));
        }

        [Test]
        public void CreateTypedConstant_WithIncompatibleValue_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.CreateTypedConstant("10", typeof(int)));
        }

        [Test]
        public void CreateTypedConstant_WithIncompatibleNullableValue_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.CreateTypedConstant(10L, typeof(int?)));
        }

        [Test]
        public void ValidateNumericArguments_WithValidArguments_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => Utils.ValidateNumericArguments(_context.Users, x => x.Score, 1));
        }

        [Test]
        public void ValidateNumericArguments_WithNullQuery_ThrowsArgumentNullException()
        {
            IQueryable<User> query = null!;
            Assert.Throws<ArgumentNullException>(() => Utils.ValidateNumericArguments(query, (Expression<Func<User, int>>)(x => x.Score), 1));
        }

        [Test]
        public void ValidateNumericArguments_WithNullProperty_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => Utils.ValidateNumericArguments<User, int>(_context.Users, null!, 1));
        }

        [Test]
        public void ValidateNumericArguments_WithNonPropertyExpression_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.ValidateNumericArguments(_context.Users, x => x.Score + 1, 1));
        }

        [Test]
        public void ValidateNumericArguments_WithNonNumericProperty_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.ValidateNumericArguments(_context.Users, x => x.Email, "value"));
        }

        [Test]
        public void ValidateNumericArguments_WithNullValue_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => Utils.ValidateNumericArguments<User, int?>(_context.Users, x => x.NullableScore, null));
        }

        [Test]
        public void IsMultiplySupportedNumericType_ExcludesUInt64()
        {
            Assert.That(Utils.IsMultiplySupportedNumericType(typeof(ulong)), Is.False);
        }

        [Test]
        public void IsMultiplySupportedNumericType_AcceptsSupportedNumericType()
        {
            Assert.That(Utils.IsMultiplySupportedNumericType(typeof(decimal)), Is.True);
            Assert.That(Utils.IsMultiplySupportedNumericType(typeof(byte)), Is.True);
        }

        [Test]
        public void IsMultiplySupportedNumericType_RejectsNonNumericType()
        {
            Assert.That(Utils.IsMultiplySupportedNumericType(typeof(string)), Is.False);
        }

        [Test]
        public void ValidateMultiplyArguments_WithSupportedNumericProperty_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => Utils.ValidateMultiplyArguments(_context.Users, x => x.Score, 2));
        }

        [Test]
        public void ValidateMultiplyArguments_WithUInt64Property_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.ValidateMultiplyArguments(_context.Users, x => x.ULongValue, 2UL));
        }

        [Test]
        public void ValidateMultiplyArguments_WithNullValue_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => Utils.ValidateMultiplyArguments<User, int?>(_context.Users, x => x.NullableScore, null));
        }

        [Test]
        public void ValidateBooleanProperty_WithBooleanProperty_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => Utils.ValidateBooleanProperty(_context.Users, x => x.IsActive));
        }

        [Test]
        public void ValidateBooleanProperty_WithNullableBooleanProperty_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.ValidateBooleanProperty(new TestEntity[0].AsQueryable(), x => x.NullableBoolean));
        }

        [Test]
        public void ValidateBooleanProperty_WithNonBooleanProperty_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.ValidateBooleanProperty(_context.Users, x => x.Email));
        }

        [Test]
        public void ValidateQueryAndProperty_WithNestedProperty_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => Utils.ValidateQueryAndProperty(_context.Users, x => x.Email.Length));
        }

        [Test]
        public void ValidateQueryAndProperty_WithFieldExpression_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.ValidateQueryAndProperty(new TestEntity[0].AsQueryable(), x => x.NumberField));
        }

        [Test]
        public void ValidatePredicate_WithValidPredicate_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => Utils.ValidatePredicate<User>(x => x.Id == 1));
        }

        [Test]
        public void ValidatePredicate_WithNullPredicate_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => Utils.ValidatePredicate<User>(null!));
        }

        [Test]
        public void GetPropertyBody_ReturnsOriginalBody()
        {
            Expression<Func<User, int>> property = x => x.Score;
            Assert.That(Utils.GetPropertyBody(property), Is.SameAs(property.Body));
        }

        [Test]
        public void BuildBinaryUpdateExpression_AddsValue()
        {
            Expression<Func<User, int>> expression = Utils.BuildBinaryUpdateExpression<User, int>(x => x.Score, 5, ExpressionType.Add);
            Assert.That(expression.Compile()(new User { Score = 10 }), Is.EqualTo(15));
        }

        [Test]
        public void BuildBinaryUpdateExpression_SubtractsValue()
        {
            Expression<Func<User, int>> expression = Utils.BuildBinaryUpdateExpression<User, int>(x => x.Score, 5, ExpressionType.Subtract);
            Assert.That(expression.Compile()(new User { Score = 10 }), Is.EqualTo(5));
        }

        [Test]
        public void BuildBinaryUpdateExpression_MultipliesValue()
        {
            Expression<Func<User, int>> expression = Utils.BuildBinaryUpdateExpression<User, int>(x => x.Score, 5, ExpressionType.Multiply);
            Assert.That(expression.Compile()(new User { Score = 10 }), Is.EqualTo(50));
        }

        [Test]
        public void BuildBinaryUpdateExpression_PromotesByteMultiplication()
        {
            Expression<Func<TestEntity, byte>> expression = Utils.BuildBinaryUpdateExpression<TestEntity, byte>(x => x.ByteValue, 3, ExpressionType.Multiply);
            Assert.That(expression.Compile()(new TestEntity { ByteValue = 4 }), Is.EqualTo((byte)12));
        }

        [Test]
        public void BuildBinaryUpdateExpression_PromotesSByteMultiplication()
        {
            Expression<Func<TestEntity, sbyte>> expression = Utils.BuildBinaryUpdateExpression<TestEntity, sbyte>(x => x.SByteValue, 3, ExpressionType.Multiply);
            Assert.That(expression.Compile()(new TestEntity { SByteValue = 4 }), Is.EqualTo((sbyte)12));
        }

        [Test]
        public void BuildBinaryUpdateExpression_PromotesNullableByteMultiplication()
        {
            Expression<Func<TestEntity, byte?>> expression = Utils.BuildBinaryUpdateExpression<TestEntity, byte?>(x => x.NullableByteValue, 3, ExpressionType.Multiply);
            Assert.That(expression.Compile()(new TestEntity { NullableByteValue = 4 }), Is.EqualTo((byte?)12));
        }

        [Test]
        public void BuildBinaryUpdateExpression_HandlesNullableProperty()
        {
            Expression<Func<User, int?>> expression = Utils.BuildBinaryUpdateExpression<User, int?>(x => x.NullableScore, 5, ExpressionType.Add);
            Assert.That(expression.Compile()(new User { NullableScore = 10 }), Is.EqualTo(15));
        }

        [Test]
        public void BuildNotUpdateExpression_InvertsBooleanProperty()
        {
            Expression<Func<User, bool>> expression = Utils.BuildNotUpdateExpression<User, bool>(x => x.IsActive);
            Assert.That(expression.Compile()(new User { IsActive = true }), Is.False);
            Assert.That(expression.Compile()(new User { IsActive = false }), Is.True);
        }

        [Test]
        public void BuildSettersExpression_CreatesSetPropertyCall()
        {
            Expression<Func<User, int>> property = x => x.Score;
            Expression<Func<User, int>> update = x => x.Score + 1;
            Expression<Func<Microsoft.EntityFrameworkCore.Query.SetPropertyCalls<User>, Microsoft.EntityFrameworkCore.Query.SetPropertyCalls<User>>> expression = Utils.BuildSettersExpression(property, update);
            MethodCallExpression body = (MethodCallExpression)expression.Body;
            Assert.That(body.Method.Name, Is.EqualTo("SetProperty"));
            Assert.That(body.Arguments.Count, Is.EqualTo(2));
        }

        [TestCase((byte)1)]
        public void CreateNumericOne_ReturnsOneForByte(byte expected)
        {
            Assert.That(Utils.CreateNumericOne<byte>(), Is.EqualTo(expected));
        }

        [Test]
        public void CreateNumericOne_ReturnsOneForAllSupportedNumericTypes()
        {
            Assert.That(Utils.CreateNumericOne<sbyte>(), Is.EqualTo((sbyte)1));
            Assert.That(Utils.CreateNumericOne<short>(), Is.EqualTo((short)1));
            Assert.That(Utils.CreateNumericOne<ushort>(), Is.EqualTo((ushort)1));
            Assert.That(Utils.CreateNumericOne<int>(), Is.EqualTo(1));
            Assert.That(Utils.CreateNumericOne<uint>(), Is.EqualTo(1U));
            Assert.That(Utils.CreateNumericOne<long>(), Is.EqualTo(1L));
            Assert.That(Utils.CreateNumericOne<ulong>(), Is.EqualTo(1UL));
            Assert.That(Utils.CreateNumericOne<float>(), Is.EqualTo(1F));
            Assert.That(Utils.CreateNumericOne<double>(), Is.EqualTo(1D));
            Assert.That(Utils.CreateNumericOne<decimal>(), Is.EqualTo(1M));
        }

        [Test]
        public void CreateNumericOne_SupportsNullableNumericType()
        {
            Assert.That(Utils.CreateNumericOne<int?>(), Is.EqualTo(1));
            Assert.That(Utils.CreateNumericOne<decimal?>(), Is.EqualTo(1M));
        }

        [Test]
        public void CreateNumericOne_WithNonNumericType_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => Utils.CreateNumericOne<bool>());
        }

        [Test]
        public void ExecuteUpdate_ExecutesUpdateAndReturnsAffectedRows()
        {
            int affected = Utils.ExecuteUpdate(_context.Users.Where(x => x.Id == 1), x => x.Score, x => x.Score + 7);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(_context.Users.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Score).Single(), Is.EqualTo(17));
            Assert.That(_context.ChangeTracker.Entries(), Is.Empty);
        }

        [Test]
        public async Task ExecuteUpdateAsync_ExecutesUpdateAndReturnsAffectedRows()
        {
            int affected = await Utils.ExecuteUpdateAsync(_context.Users.Where(x => x.Id == 1), x => x.Score, x => x.Score + 9);
            Assert.That(affected, Is.EqualTo(1));
            Assert.That(await _context.Users.AsNoTracking().Where(x => x.Id == 1).Select(x => x.Score).SingleAsync(), Is.EqualTo(19));
            Assert.That(_context.ChangeTracker.Entries(), Is.Empty);
        }

        [Test]
        public void ArgumentNullExceptionOrContinue_WithNullValue_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => Utils.ArgumentNullExceptionOrContinue<string>(null!, "value"));
        }

        [Test]
        public void ArgumentNullExceptionOrContinue_WithNonNullValue_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => Utils.ArgumentNullExceptionOrContinue("value", "value"));
        }

        private enum TestEnum
        {
            Value
        }

        private sealed class TestEntity
        {
            public byte ByteValue { get; set; }
            public byte? NullableByteValue { get; set; }
            public sbyte SByteValue { get; set; }
            public bool? NullableBoolean { get; set; }
            public int NumberField = 0;
        }
    }
}
