using System;
using System.IO;
using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace FluentQuery.Xml;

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
