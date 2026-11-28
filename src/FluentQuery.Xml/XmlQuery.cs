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
