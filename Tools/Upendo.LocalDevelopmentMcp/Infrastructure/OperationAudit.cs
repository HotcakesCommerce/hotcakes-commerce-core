using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Upendo.LocalDevelopmentMcp.Infrastructure;

/// <summary>Writes privacy-safe, structured operation telemetry to the configured local logging pipeline.</summary>
public sealed class OperationAudit(ILogger<OperationAudit> logger)
{
    public T Execute<T>(
        string operation,
        string scope,
        bool approved,
        bool readOnly,
        Func<T> action,
        Func<T, string> resultClass)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = action();
            Log(operation, scope, approved, readOnly, stopwatch.ElapsedMilliseconds, true, resultClass(result), "none");
            return result;
        }
        catch (Exception exception)
        {
            Log(operation, scope, approved, readOnly, stopwatch.ElapsedMilliseconds, false, "exception", GetFailureCategory(exception));
            throw;
        }
    }

    public async Task<T> ExecuteAsync<T>(
        string operation,
        string scope,
        bool approved,
        bool readOnly,
        Func<Task<T>> action,
        Func<T, string> resultClass)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var result = await action();
            Log(operation, scope, approved, readOnly, stopwatch.ElapsedMilliseconds, true, resultClass(result), "none");
            return result;
        }
        catch (Exception exception)
        {
            Log(operation, scope, approved, readOnly, stopwatch.ElapsedMilliseconds, false, "exception", GetFailureCategory(exception));
            throw;
        }
    }

    private void Log(
        string operation,
        string scope,
        bool approved,
        bool readOnly,
        long durationMilliseconds,
        bool success,
        string resultClass,
        string failureCategory) =>
        logger.LogInformation(
            "MCP operation {Operation} completed: scope={Scope}, approved={Approved}, readOnly={ReadOnly}, durationMs={DurationMilliseconds}, success={Success}, resultClass={ResultClass}, failureCategory={FailureCategory}",
            operation,
            SanitizeScope(scope),
            approved,
            readOnly,
            durationMilliseconds,
            success,
            resultClass,
            failureCategory);

    private static string SanitizeScope(string scope)
    {
        if (string.IsNullOrWhiteSpace(scope) || scope.Length > 256 || Path.IsPathRooted(scope) || scope.Contains("..", StringComparison.Ordinal))
        {
            return "<redacted>";
        }

        foreach (var character in scope)
        {
            if (!char.IsLetterOrDigit(character) && character is not ('.' or '/' or '\\' or '_' or '-'))
            {
                return "<redacted>";
            }
        }

        return scope.Replace('\\', '/');
    }

    private static string GetFailureCategory(Exception exception) => exception switch
    {
        OperationCanceledException => "canceled",
        TimeoutException => "timeout",
        UnauthorizedAccessException => "authorization",
        ArgumentException => "invalid_input",
        FileNotFoundException or DirectoryNotFoundException => "not_found",
        InvalidOperationException => "invalid_operation",
        _ => "unexpected"
    };
}
