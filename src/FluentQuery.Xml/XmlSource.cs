using System;
using System.IO;
using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace FluentQuery.Xml;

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
