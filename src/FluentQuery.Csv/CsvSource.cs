using System.Diagnostics.Contracts;
using FluentQuery.Csv.Internal;

namespace FluentQuery.Csv;

/// <summary>CSV ainda não lido. Escolha como ler cada registro: <see cref="AsRows"/> devolve cada linha como dicionário.</summary>
/// <remarks>
/// Nada é lido até a consulta ser enumerada. Uma fonte de <see cref="System.IO.Stream"/> ou de
/// <see cref="System.IO.TextReader"/> só pode ser percorrida uma vez; texto, quantas vezes for preciso.
/// </remarks>
/// <example>
/// <code>
/// using FluentQuery.Csv;
///
/// CsvSource fonte = CsvQuery.FromCsv(vendasCsv);
/// var lojas = fonte.AsRows().Select(r =&gt; r["loja"]).Distinct().ToList();
/// </code>
/// </example>
public sealed class CsvSource
{
    private readonly CsvInput _input;
    private readonly CsvOptions _options;

    internal CsvSource(CsvInput input, CsvOptions options)
    {
        _input = input;
        _options = options;
    }

    /// <summary>FROM csv: cada registro vira um <see cref="CsvRow"/>, com os campos por nome de coluna.</summary>
    /// <returns>Consulta sobre as linhas, lidas uma a uma quando a consulta for enumerada.</returns>
    /// <example>
    /// <code>
    /// using FluentQuery.Csv;
    ///
    /// var semDesconto = CsvQuery.FromCsv(vendasCsv).AsRows().Where(r =&gt; r["desconto"]).IsNull().Count();   // 2
    /// </code>
    /// </example>
    [Pure]
    public Query<CsvRow> AsRows()
    {
        var options = _options;
        return Query.From(new CsvRecords<CsvRow>(_input, options, _ => (parser, header) => ReadRow(parser, header, options)));
    }

    private static CsvRow ReadRow(CsvParser parser, CsvHeader header, CsvOptions options)
    {
        var values = new string?[parser.FieldCount];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = parser.FieldText(i);
        }

        return new CsvRow(header, values, parser.RecordLine, parser.RecordNumber, options);
    }
}
