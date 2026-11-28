using Assembly = System.Reflection.Assembly;
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

namespace FluentQuery.ArchitectureTests;

internal static class Assemblies
{
    public static readonly Assembly Core = typeof(Query).Assembly;
    public static readonly Assembly Xml = typeof(FluentQuery.Xml.XmlQuery).Assembly;
    public static readonly Assembly DependencyInjection = typeof(FluentQueryServiceCollectionExtensions).Assembly;

    public static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(Core, Xml, DependencyInjection)
        .Build();
}
