using System;
using System.Collections.Generic;

namespace FluentQuery;

/// <summary>Implementação padrão de <see cref="IQueryFactory"/>.</summary>
/// <param name="options">Opções aplicadas a todas as consultas criadas.</param>
public sealed class QueryFactory(FluentQueryOptions options) : IQueryFactory
{
    private readonly FluentQueryOptions _options = options ?? throw new ArgumentNullException(nameof(options));

    /// <inheritdoc/>
    public Query<T> From<T>(IEnumerable<T> source) => Query.From(source, _options);
}
