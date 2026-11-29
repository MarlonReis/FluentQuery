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
    public static readonly Assembly Json = typeof(FluentQuery.Json.JsonDeserializationException).Assembly;
    public static readonly Assembly Csv = typeof(FluentQuery.Csv.CsvFormatException).Assembly;

    /// <summary>Pacotes opcionais: cada um depende só do núcleo.</summary>
    public static readonly Assembly[] Optional = [Xml, DependencyInjection, InPlace, Json, Csv];

    public static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(Core, Xml, DependencyInjection, InPlace, Json, Csv)
        .Build();

    public static Assembly ByName(string name) => name switch
    {
        "FluentQuery" => Core,
        "FluentQuery.Xml" => Xml,
        "FluentQuery.InPlace" => InPlace,
        "FluentQuery.Json" => Json,
        "FluentQuery.Csv" => Csv,
        "FluentQuery.Extensions.DependencyInjection" => DependencyInjection,
        _ => throw new System.ArgumentOutOfRangeException(nameof(name), name, "Assembly desconhecido."),
    };
}
