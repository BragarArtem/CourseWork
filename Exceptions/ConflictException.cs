public class ConflictException : Exception
{
    public string EntityName { get; }

    public ConflictException(string entityName, string message)
        : base(message)
    {
        EntityName = entityName;
    }

    public ConflictException(string entityName, string message, Exception innerException)
        : base(message, innerException)
    {
        EntityName = entityName;
    }
}
