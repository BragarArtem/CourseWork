using Microsoft.EntityFrameworkCore;
using Npgsql;

public class DbExceptionMapperTests
{
    [Fact]
    public void Map_ConcurrencyException_ReturnsConflictException()
    {
        var ex = new DbUpdateConcurrencyException("concurrency");
        var mapped = DbExceptionMapper.Map(ex, "Recipe");

        var conflict = Assert.IsType<ConflictException>(mapped);
        Assert.Equal("Recipe", conflict.EntityName);
    }

    [Theory]
    [InlineData("23505")]
    [InlineData("23503")]
    public void Map_UniqueOrForeignKeyViolation_ReturnsConflictException(string sqlState)
    {
        var pgEx = new PostgresException("error", "ERROR", "ERROR", sqlState, constraintName: "IX_Test");
        var ex = new DbUpdateException("db error", pgEx);

        var mapped = DbExceptionMapper.Map(ex, "Recipe");

        var conflict = Assert.IsType<ConflictException>(mapped);
        Assert.Equal("Recipe", conflict.EntityName);
    }

    [Fact]
    public void Map_CheckViolation_ReturnsValidationException()
    {
        var pgEx = new PostgresException("check error", "ERROR", "ERROR", "23514", constraintName: "CK_Quantity");
        var ex = new DbUpdateException("db error", pgEx);

        var mapped = DbExceptionMapper.Map(ex, "Recipe");

        var validation = Assert.IsType<ValidationException>(mapped);
        Assert.Equal("CK_Quantity", validation.Field);
    }

    [Fact]
    public void Map_UnknownDbUpdateException_ReturnsOriginal()
    {
        var ex = new DbUpdateException("unknown", new Exception("inner"));
        var mapped = DbExceptionMapper.Map(ex, "Recipe");

        Assert.Same(ex, mapped);
    }
}
