using Assembly = System.Reflection.Assembly;
using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

namespace FluentQuery.ArchitectureTests;

internal static class Assemblies
{
    public static readonly Assembly Core = typeof(Query).Assembly;
    public static readonly Assembly Xml = typeof(FluentQuery.Xml.XmlQuery).Assembly;
    public static readonly Assembly DependencyInjection = typeof(FluentQueryServiceCollectionExtensions).Assembly;
    public static readonly Assembly InPlace = typeof(FluentQuery.InPlace.InPlaceExtensions).Assembly;

    /// <summary>Pacotes opcionais: cada um depende só do núcleo.</summary>
    public static readonly Assembly[] Optional = [Xml, DependencyInjection, InPlace];

    public static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(Core, Xml, DependencyInjection, InPlace)
        .Build();

    public static Assembly ByName(string name) => name switch
    {
        "FluentQuery" => Core,
        "FluentQuery.Xml" => Xml,
        "FluentQuery.InPlace" => InPlace,
        "FluentQuery.Extensions.DependencyInjection" => DependencyInjection,
        _ => throw new System.ArgumentOutOfRangeException(nameof(name), name, "Assembly desconhecido."),
    };
}
