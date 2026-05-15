namespace BackHackaton.Application.Common.Models;

public class Result<T>
{
    public bool IsSuccess { get; private set; }
    public T? Data { get; private set; }
    public string? Error { get; private set; }
    public List<string> Errors { get; private set; } = new();
    public int StatusCode { get; private set; }

    private Result() { }

    public static Result<T> Success(T data, int statusCode = 200)
        => new() { IsSuccess = true, Data = data, StatusCode = statusCode };

    public static Result<T> Failure(string error, int statusCode = 400)
        => new() { IsSuccess = false, Error = error, StatusCode = statusCode, Errors = new List<string> { error } };

    public static Result<T> Failure(List<string> errors, int statusCode = 400)
        => new() { IsSuccess = false, Error = errors.FirstOrDefault(), Errors = errors, StatusCode = statusCode };

    public static Result<T> NotFound(string error = "Resource not found")
        => Failure(error, 404);

    public static Result<T> Unauthorized(string error = "Unauthorized")
        => Failure(error, 401);

    public static Result<T> Forbidden(string error = "Forbidden")
        => Failure(error, 403);
}

public class Result
{
    public bool IsSuccess { get; private set; }
    public string? Error { get; private set; }
    public List<string> Errors { get; private set; } = new();
    public int StatusCode { get; private set; }

    private Result() { }

    public static Result Success(int statusCode = 200)
        => new() { IsSuccess = true, StatusCode = statusCode };

    public static Result Failure(string error, int statusCode = 400)
        => new() { IsSuccess = false, Error = error, StatusCode = statusCode, Errors = new List<string> { error } };
}
