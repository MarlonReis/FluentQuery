using System;
using System.Diagnostics.Contracts;
using System.IO;
using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace FluentQuery.Xml;

/// <summary>Documento XML ainda não desserializado.</summary>
/// <example>
/// <code>
/// using FluentQuery.Xml;
///
/// var fonte = XmlQuery.FromXml(notaXml);
/// var tamanho = fonte.Xml.Length;
/// </code>
/// </example>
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
    /// <example>
    /// <code>
    /// using FluentQuery.Xml;
    ///
    /// var padrao = XmlQuery.FromXml(notaXml).As&lt;Nota&gt;();                                                  // XmlSerializer seguro (sem DTD)
    /// var proprio = XmlQuery.FromXml(notaXml).As(xml =&gt; new Nota { Numero = "manual", Valor = xml.Length });   // desserializador próprio
    /// </code>
    /// </example>
    [Pure]
    public XmlDocumentSource<T> As<T>(Func<string, T>? deserializer = null)
        => new(Xml, deserializer ?? XmlDeserializers.Resolve<T>());
}
