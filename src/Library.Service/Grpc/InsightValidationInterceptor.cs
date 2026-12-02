using Grpc.Core;
using Grpc.Core.Interceptors;
using Library.Domain.Insights;

namespace Library.Service.Grpc;

/// <summary>
/// The reader rejects bad queries with a domain exception. Callers of the service only see gRPC status codes.
/// </summary>
public sealed class InsightValidationInterceptor : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (InsightValidationException exception)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, exception.Message));
        }
    }
}
