using System.Reflection;
using FlixFind.Data;

namespace FlixFind.Api.Tests;

/// <summary>Keeps endpoints thin: they call a service, and only services touch the database.</summary>
public sealed class EndpointConventionTests
{
    private static IEnumerable<MethodInfo> EndpointMethods() =>
        typeof(Program).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: true, IsSealed: true } && t.Name.EndsWith("Endpoints", StringComparison.Ordinal))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly));

    [Fact]
    public void There_are_endpoint_classes_to_check()
    {
        Assert.NotEmpty(EndpointMethods());
    }

    [Fact]
    public void No_endpoint_takes_the_DbContext()
    {
        var offenders = EndpointMethods()
            .Where(m => m.GetParameters().Any(p => p.ParameterType == typeof(FlixFindDbContext)))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}")
            .ToArray();

        Assert.True(offenders.Length == 0, $"Endpoints must call a service, not FlixFindDbContext: {string.Join(", ", offenders)}");
    }
}
