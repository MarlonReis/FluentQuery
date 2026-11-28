using System;
using System.Collections.Generic;

namespace FluentQuery;

/// <summary>Cria consultas com opções definidas na raiz de composição (por exemplo, via injeção de dependência).</summary>
public interface IQueryFactory
{
    /// <summary>FROM coleção, com as opções da fábrica.</summary>
    /// <typeparam name="T">Tipo das linhas.</typeparam>
    /// <param name="source">Coleção de origem.</param>
    /// <returns>Uma nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="source"/> é nulo.</exception>
    Query<T> From<T>(IEnumerable<T> source);
}
