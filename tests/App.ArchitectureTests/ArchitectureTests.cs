using System.Reflection;
using NetArchTest.Rules;

namespace App.ArchitectureTests;

/// The layer rules, checked on every test run. A forbidden reference fails the build in CI.
public class ArchitectureTests
{
    private static readonly Assembly Domain = typeof(App.Domain.Common.BaseEntity).Assembly;
    private static readonly Assembly Application = typeof(App.Application.DependencyInjection).Assembly;
    private static readonly Assembly Infrastructure = typeof(App.Infrastructure.DependencyInjection).Assembly;
    private static readonly Assembly Persistence = typeof(App.Persistence.DependencyInjection).Assembly;

    [Fact]
    public void Domain_depends_on_nothing() =>
        AssertNoDependency(Domain,
            "App.Application", "App.Infrastructure", "App.Persistence", "App.API", "Microsoft.EntityFrameworkCore");

    [Fact]
    public void Application_does_not_know_the_outer_layers() =>
        AssertNoDependency(Application,
            "App.Infrastructure", "App.Persistence", "App.API",
            "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Hangfire", "SkiaSharp");

    [Fact]
    public void Infrastructure_does_not_know_persistence_or_api() =>
        AssertNoDependency(Infrastructure, "App.Persistence", "App.API");

    [Fact]
    public void Persistence_does_not_know_infrastructure_or_api() =>
        AssertNoDependency(Persistence, "App.Infrastructure", "App.API");

    /// A feature never reaches into another one. Shared things belong in Common.
    [Fact]
    public void Features_do_not_reach_into_each_other()
    {
        const string prefix = "App.Application.Features.";
        var features = Application.GetTypes()
            .Select(t => t.Namespace)
            .Where(ns => ns is not null && ns.StartsWith(prefix, StringComparison.Ordinal))
            .Select(ns => ns![prefix.Length..].Split('.')[0])
            .Distinct()
            .ToList();

        foreach (var feature in features)
        {
            var others = features.Where(f => f != feature).Select(f => prefix + f).ToArray();
            if (others.Length == 0)
                continue;

            var result = Types.InAssembly(Application)
                .That().ResideInNamespace(prefix + feature)
                .ShouldNot().HaveDependencyOnAny(others)
                .GetResult();

            Assert.True(result.IsSuccessful,
                $"{feature} reaches into another feature: {string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>())}");
        }
    }

    private static void AssertNoDependency(Assembly assembly, params string[] forbidden)
    {
        var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();
        Assert.True(result.IsSuccessful,
            $"Forbidden dependency in: {string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>())}");
    }
}