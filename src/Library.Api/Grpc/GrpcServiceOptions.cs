namespace Library.Api.Grpc;

public sealed class GrpcServiceOptions
{
    public const string SectionName = "Grpc";

    public string ServiceAddress { get; set; } = "http://localhost:8081";
}
