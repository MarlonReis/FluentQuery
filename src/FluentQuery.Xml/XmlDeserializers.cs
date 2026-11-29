using System;
using System.Diagnostics.Contracts;
using System.IO;
using System.Reflection;
using System.Xml;
using System.Xml.Serialization;

namespace FluentQuery.Xml;

internal static class XmlDeserializers
{
    /// <summary>Limite de tamanho do documento (caracteres), contra documentos gigantes.</summary>
    internal const long MaxCharactersInDocument = 50_000_000;

    [Pure]
    public static Func<string, T> Resolve<T>()
    {
        var method = typeof(T).GetMethod("Deserialize", BindingFlags.Public | BindingFlags.Static, [typeof(string)]);

        if (method is not null && method.ReturnType == typeof(T))
        {
            return method.CreateDelegate<Func<string, T>>();
        }

        return WithXmlSerializer<T>;
    }

    [Pure]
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
