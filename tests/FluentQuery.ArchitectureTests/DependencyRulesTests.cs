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
                .Or().ResideInAssembly(Assemblies.DependencyInjection))
            .Because("o núcleo não pode conhecer XML, DI ou casos de uso")
            .Check(Assemblies.Architecture);

    [Fact]
    public void OptionalPackages_DoNotDependOnEachOther()
    {
        Types().That().ResideInAssembly(Assemblies.Xml)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Assemblies.DependencyInjection))
            .Check(Assemblies.Architecture);

        Types().That().ResideInAssembly(Assemblies.DependencyInjection)
            .Should().NotDependOnAny(Types().That().ResideInAssembly(Assemblies.Xml))
            .Check(Assemblies.Architecture);
    }

    [Fact]
    public void InternalNamespaces_AreFreeOfCycles()
        => SliceRuleDefinition.Slices()
            .Matching("FluentQuery.Internal.(*)")
            .Should().BeFreeOfCycles()
            .Check(Assemblies.Architecture);
}
