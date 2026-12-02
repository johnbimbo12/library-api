namespace Library.SystemTests;

public class ArchitectureTests
{
    [Fact]
    public void The_http_api_does_not_reference_the_service_assembly()
    {
        var referenced = typeof(Library.Api.Program).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name);

        Assert.Contains("Library.Contracts", referenced);
        Assert.Contains("Library.Domain", referenced);
        Assert.DoesNotContain("Library.Service", referenced);
    }
}
