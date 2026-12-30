namespace ClubEventApproval.Api.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }

    protected AppException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class BusinessRuleException : AppException
{
    public BusinessRuleException(string message) : base(message, StatusCodes.Status400BadRequest) { }
}

public class ValidationAppException : AppException
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationAppException(IDictionary<string, string[]> errors, string message = "Doğrulama hataları oluştu.")
        : base(message, StatusCodes.Status400BadRequest)
    {
        Errors = errors;
    }
}

public class UnauthorizedAppException : AppException
{
    public UnauthorizedAppException(string message) : base(message, StatusCodes.Status401Unauthorized) { }
}

public class ForbiddenAccessException : AppException
{
    public ForbiddenAccessException(string message) : base(message, StatusCodes.Status403Forbidden) { }
}

public class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message, StatusCodes.Status404NotFound) { }
}

public class ConflictException : AppException
{
    public ConflictException(string message) : base(message, StatusCodes.Status409Conflict) { }
}
