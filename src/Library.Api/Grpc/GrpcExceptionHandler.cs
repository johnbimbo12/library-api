using Grpc.Core;
using Microsoft.AspNetCore.Diagnostics;

namespace Library.Api.Grpc;

/// <summary>
/// Turns a failed gRPC call into a Problem Details response. Validation that can be done locally never reaches this handler.
/// </summary>
public sealed class GrpcExceptionHandler(ILogger<GrpcExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not RpcException rpc)
        {
            return false;
        }

        var status = rpc.StatusCode switch
        {
            StatusCode.NotFound => StatusCodes.Status404NotFound,
            StatusCode.InvalidArgument => StatusCodes.Status400BadRequest,
            StatusCode.Unavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status502BadGateway,
        };

        if (status == StatusCodes.Status502BadGateway)
        {
            logger.LogError(exception, "Library service call failed with status {GrpcStatus}.", rpc.StatusCode);
        }

        var title = status switch
        {
            StatusCodes.Status404NotFound => "Resource not found",
            StatusCodes.Status400BadRequest => "Invalid request",
            StatusCodes.Status503ServiceUnavailable => "Library service unavailable",
            _ => "Library service call failed",
        };

        await Results.Problem(
            title: title,
            detail: rpc.Status.Detail,
            statusCode: status,
            instance: httpContext.Request.Path).ExecuteAsync(httpContext);

        return true;
    }
}
