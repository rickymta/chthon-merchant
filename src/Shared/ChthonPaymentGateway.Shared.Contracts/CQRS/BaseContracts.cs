using MediatR;

namespace ChthonPaymentGateway.Shared.Contracts.CQRS;

/// <summary>
/// Base interface for all commands
/// </summary>
public interface ICommand : IRequest<CommandResult>
{
}

/// <summary>
/// Base interface for commands with typed response
/// </summary>
public interface ICommand<TResponse> : IRequest<CommandResult<TResponse>>
{
}

/// <summary>
/// Base interface for all queries
/// </summary>
public interface IQuery<TResponse> : IRequest<QueryResult<TResponse>>
{
}

/// <summary>
/// Base interface for command handlers
/// </summary>
public interface ICommandHandler<in TCommand> : IRequestHandler<TCommand, CommandResult>
    where TCommand : ICommand
{
}

/// <summary>
/// Base interface for command handlers with typed response
/// </summary>
public interface ICommandHandler<in TCommand, TResponse> : IRequestHandler<TCommand, CommandResult<TResponse>>
    where TCommand : ICommand<TResponse>
{
}

/// <summary>
/// Base interface for query handlers
/// </summary>
public interface IQueryHandler<in TQuery, TResponse> : IRequestHandler<TQuery, QueryResult<TResponse>>
    where TQuery : IQuery<TResponse>
{
}

/// <summary>
/// Command result wrapper
/// </summary>
public class CommandResult
{
    public bool IsSuccess { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorCode { get; init; }
    public List<string> ValidationErrors { get; init; } = new();
    public Dictionary<string, object> Metadata { get; init; } = new();

    public static CommandResult Success(Dictionary<string, object>? metadata = null)
    {
        return new CommandResult
        {
            IsSuccess = true,
            Metadata = metadata ?? new Dictionary<string, object>()
        };
    }

    public static CommandResult Failure(string errorMessage, string? errorCode = null, List<string>? validationErrors = null)
    {
        return new CommandResult
        {
            IsSuccess = false,
            ErrorMessage = errorMessage,
            ErrorCode = errorCode,
            ValidationErrors = validationErrors ?? new List<string>()
        };
    }

    public static CommandResult ValidationFailure(List<string> validationErrors)
    {
        return new CommandResult
        {
            IsSuccess = false,
            ErrorMessage = "Validation failed",
            ErrorCode = "VALIDATION_ERROR",
            ValidationErrors = validationErrors
        };
    }
}

/// <summary>
/// Command result with typed response
/// </summary>
public class CommandResult<T> : CommandResult
{
    public T? Data { get; init; }

    public static CommandResult<T> Success(T data, Dictionary<string, object>? metadata = null)
    {
        return new CommandResult<T>
        {
            IsSuccess = true,
            Data = data,
            Metadata = metadata ?? new Dictionary<string, object>()
        };
    }

    public static new CommandResult<T> Failure(string errorMessage, string? errorCode = null, List<string>? validationErrors = null)
    {
        return new CommandResult<T>
        {
            IsSuccess = false,
            ErrorMessage = errorMessage,
            ErrorCode = errorCode,
            ValidationErrors = validationErrors ?? new List<string>()
        };
    }

    public static new CommandResult<T> ValidationFailure(List<string> validationErrors)
    {
        return new CommandResult<T>
        {
            IsSuccess = false,
            ErrorMessage = "Validation failed",
            ErrorCode = "VALIDATION_ERROR",
            ValidationErrors = validationErrors
        };
    }
}

/// <summary>
/// Query result wrapper
/// </summary>
public class QueryResult<T>
{
    public bool IsSuccess { get; init; }
    public T? Data { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorCode { get; init; }
    public int? TotalCount { get; init; } // For paginated results
    public Dictionary<string, object> Metadata { get; init; } = new();

    public static QueryResult<T> Success(T data, int? totalCount = null, Dictionary<string, object>? metadata = null)
    {
        return new QueryResult<T>
        {
            IsSuccess = true,
            Data = data,
            TotalCount = totalCount,
            Metadata = metadata ?? new Dictionary<string, object>()
        };
    }

    public static QueryResult<T> Failure(string errorMessage, string? errorCode = null)
    {
        return new QueryResult<T>
        {
            IsSuccess = false,
            ErrorMessage = errorMessage,
            ErrorCode = errorCode
        };
    }

    public static QueryResult<T> NotFound(string? message = null)
    {
        return new QueryResult<T>
        {
            IsSuccess = false,
            ErrorMessage = message ?? "Resource not found",
            ErrorCode = "NOT_FOUND"
        };
    }
}
