using Microsoft.EntityFrameworkCore;
using Npgsql;

public static class DbExceptionMapper
{
    public static Exception Map(DbUpdateException ex, string entityName)
    {
        if (ex is DbUpdateConcurrencyException)
        {
            return new ConflictException(
                entityName,
                $"Сутність '{entityName}' була змінена іншим користувачем або видалена.",
                ex);
        }

        if (ex.InnerException is PostgresException pgEx)
        {
            var constraint = pgEx.ConstraintName ?? entityName;

            return pgEx.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => new ConflictException(
                    entityName,
                    $"Запис у '{entityName}' порушує обмеження унікальності ({constraint}).",
                    ex),

                PostgresErrorCodes.ForeignKeyViolation => new ConflictException(
                    entityName,
                    $"Операція з '{entityName}' порушує зв'язок зовнішнього ключа ({constraint}).",
                    ex),

                PostgresErrorCodes.CheckViolation => new ValidationException(
                    constraint,
                    $"Дані для '{entityName}' не відповідають обмеженню перевірки ({constraint}).",
                    ex),

                _ => ex
            };
        }

        return ex;
    }
}
