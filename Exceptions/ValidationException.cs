public class ValidationException : Exception
{
    public string Field { get; }

    public ValidationException(string field, string message)
        : base(message)
    {
        Field = field;
    }

    public ValidationException(string field, string message, Exception innerException)
        : base(message, innerException)
    {
        Field = field;
    }
}
