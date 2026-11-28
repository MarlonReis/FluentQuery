using System;
using System.IO;
using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace FluentQuery.Xml;

/// <summary>Ponto de entrada para consultas sobre documentos XML: <c>XmlQuery.FromXml(xml).As&lt;T&gt;().FromItem()</c>.</summary>
/// <remarks>
/// O núcleo <c>FluentQuery</c> não conhece XML; por isso este ponto de entrada é <c>XmlQuery</c>, e não
/// <c>Query.FromXml</c> (o C# 12 não permite estender uma classe estática de outro assembly). Ver ADR 0002.
/// </remarks>
public static class XmlQuery
{
    /// <summary>FROM xml: começa uma consulta a partir do texto de um documento XML.</summary>
    /// <param name="xml">Documento XML.</param>
    /// <returns>Fonte XML; continue com <see cref="XmlSource.As{T}(Func{string, T}?)"/>.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="xml"/> é nulo.</exception>
    public static XmlSource FromXml(string xml)
    {
        ArgumentNullException.ThrowIfNull(xml);
        return new XmlSource(xml);
    }
}

/// <summary>Documento XML ainda não desserializado.</summary>
public sealed class XmlSource
{
    internal XmlSource(string xml) => Xml = xml;

    /// <summary>O texto XML.</summary>
    public string Xml { get; }

    /// <summary>Define o tipo do documento e como desserializá-lo.</summary>
    /// <remarks>
    /// Ordem de resolução do desserializador: (1) <paramref name="deserializer"/>, quando informado;
    /// (2) método estático público <c>T Deserialize(string)</c> do próprio tipo <typeparamref name="T"/>;
    /// (3) <see cref="XmlSerializer"/>, com DTD proibido e sem resolução de entidades externas (anti-XXE).
    /// </remarks>
    /// <typeparam name="T">Tipo do documento.</typeparam>
    /// <param name="deserializer">Desserializador opcional.</param>
    /// <returns>Documento tipado.</returns>
    public XmlDocumentSource<T> As<T>(Func<string, T>? deserializer = null)
        => new(Xml, deserializer ?? XmlDeserializers.Resolve<T>());
}

/// <summary>Documento XML tipado, pronto para virar consulta.</summary>
/// <typeparam name="T">Tipo do documento.</typeparam>
public sealed class XmlDocumentSource<T>
{
    private readonly string _xml;
    private readonly Func<string, T> _deserializer;

    internal XmlDocumentSource(string xml, Func<string, T> deserializer)
    {
        _xml = xml;
        _deserializer = deserializer;
    }

    /// <summary>Desserializa o documento.</summary>
    /// <returns>O documento.</returns>
    /// <exception cref="FormatException">Quando o XML está malformado ou não corresponde a <typeparamref name="T"/>.</exception>
    public T Deserialize() => _deserializer(_xml);

    /// <summary>FROM item: consulta de uma única linha com o documento desserializado.</summary>
    /// <returns>Consulta sobre o documento.</returns>
    /// <exception cref="FormatException">Quando o XML está malformado ou não corresponde a <typeparamref name="T"/>.</exception>
    public Query<T> FromItem() => Query.FromItem(Deserialize());
}

internal static class XmlDeserializers
{
    /// <summary>Limite de tamanho do documento (caracteres), contra documentos gigantes.</summary>
    internal const long MaxCharactersInDocument = 50_000_000;

    public static Func<string, T> Resolve<T>()
    {
        var method = typeof(T).GetMethod("Deserialize", BindingFlags.Public | BindingFlags.Static, [typeof(string)]);

        if (method is not null && method.ReturnType == typeof(T))
        {
            return method.CreateDelegate<Func<string, T>>();
        }

        return WithXmlSerializer<T>;
    }

    public static XmlReaderSettings SafeSettings() => new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = MaxCharactersInDocument,
        MaxCharactersFromEntities = 0,
        IgnoreComments = true,
    };

    private static T WithXmlSerializer<T>(string xml)
    {
        var serializer = new XmlSerializer(typeof(T));

        try
        {
            using var text = new StringReader(xml);
            using var reader = XmlReader.Create(text, SafeSettings());
            return (T)serializer.Deserialize(reader)!;
        }
        catch (InvalidOperationException ex)
        {
            throw new FormatException(
                $"Não foi possível desserializar o XML como {typeof(T).Name}: {ex.Message} Verifique o elemento raiz, o namespace e os tipos dos campos.",
                ex);
        }
        catch (XmlException ex)
        {
            throw new FormatException($"XML malformado ou com DTD (proibido por segurança): {ex.Message}", ex);
        }
    }
}
