using System;
using System.Linq;
using ArchUnitNET.Fluent.Slices;
using ArchUnitNET.xUnit;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace FluentQuery.ArchitectureTests;

/// <summary>Princípio D e regras de módulos: o núcleo só depende da BCL.</summary>
public class DependencyRulesTests
{
    [Fact]
    public void Core_ReferencesOnlyTheBaseClassLibrary()
    {
        var references = Assemblies.Core.GetReferencedAssemblies().Select(a => a.Name!).ToArray();
        Assert.All(references, name => Assert.True(
            name.StartsWith("System", StringComparison.Ordinal) || name is "netstandard" or "mscorlib",
            $"O núcleo referencia '{name}', que não é da BCL."));
    }

    [Fact]
    public void Core_DoesNotDependOnXmlDiOrUseCases()
        => Types().That().ResideInAssembly(Assemblies.Core)
            .Should().NotDependOnAny(Types().That().ResideInNamespace("System.Xml")
                .Or().ResideInNamespace("System.Xml.Serialization")
                .Or().ResideInNamespace("Microsoft.Extensions.DependencyInjection")
                .Or().ResideInAssembly(Assemblies.Xml)
                .Or().ResideInAssembly(Assemblies.DependencyInjection)
                .Or().ResideInAssembly(Assemblies.InPlace))
            .Because("o núcleo não pode conhecer XML, DI ou casos de uso")
            .Check(Assemblies.Architecture);

    [Fact]
    public void OptionalPackages_DoNotDependOnEachOther()
    {
        foreach (var package in Assemblies.Optional)
        {
            foreach (var other in Assemblies.Optional.Where(a => a != package))
            {
                Types().That().ResideInAssembly(package)
                    .Should().NotDependOnAny(Types().That().ResideInAssembly(other))
                    .Because("cada pacote opcional depende só do núcleo")
                    .Check(Assemblies.Architecture);
            }
        }
    }

    [Theory]
    [InlineData("FluentQuery.Xml")]
    [InlineData("FluentQuery.InPlace")]
    [InlineData("FluentQuery.Extensions.DependencyInjection")]
    public void OptionalPackages_ReferenceOnlyTheCoreAmongLibraryAssemblies(string assemblyName)
    {
        var libraries = Assemblies.ByName(assemblyName).GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => name.StartsWith("FluentQuery", StringComparison.Ordinal))
            .ToArray();
        Assert.Equal(["FluentQuery"], libraries);
    }

    [Fact]
    public void InternalNamespaces_AreFreeOfCycles()
        => SliceRuleDefinition.Slices()
            .Matching("FluentQuery.Internal.(*)")
            .Should().BeFreeOfCycles()
            .Check(Assemblies.Architecture);
}
