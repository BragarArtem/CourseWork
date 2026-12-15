public class NotFoundException : Exception
{
    public string EntityName { get; }

    public NotFoundException(string entityName, string message)
        : base(message)
    {
        EntityName = entityName;
    }

    public NotFoundException(string entityName, string message, Exception innerException)
        : base(message, innerException)
    {
        EntityName = entityName;
    }
}
