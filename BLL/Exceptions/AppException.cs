namespace BLL.Exceptions;

public class AppException(string message, int statusCode = 400) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public class NotFoundException(string message) : AppException(message, 404);

public class ValidationException(string message, IEnumerable<string>? errors = null)
    : AppException(message, 400)
{
    public IEnumerable<string> Errors { get; } = errors ?? [];
}

public class UnauthorizedException(string message = "Non autorisé") : AppException(message, 401);

public class ConflictException(string message) : AppException(message, 409);
