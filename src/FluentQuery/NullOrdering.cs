namespace FluentQuery;

/// <summary>Posição dos nulos na ordenação (<c>NULLS FIRST</c> / <c>NULLS LAST</c>).</summary>
/// <remarks>
/// O padrão SQL deixa a posição padrão a cargo de cada banco. O FluentQuery adota, em <see cref="Default"/>,
/// a convenção de PostgreSQL e Oracle: o nulo se comporta como maior que qualquer valor. Para reproduzir
/// SQL Server, SQLite ou MySQL, use <see cref="SqlServer"/>. Veja o ADR 0006.
/// </remarks>
public enum NullOrdering
{
    /// <summary>
    /// Nulos por último no crescente e primeiro no decrescente (o nulo é o maior valor), como no PostgreSQL e no Oracle.
    /// </summary>
    Default,

    /// <summary><c>NULLS FIRST</c>: nulos sempre primeiro.</summary>
    First,

    /// <summary><c>NULLS LAST</c>: nulos sempre por último.</summary>
    Last,

    /// <summary>
    /// Nulos primeiro no crescente e por último no decrescente (o nulo é o menor valor), como no SQL Server,
    /// no SQLite e no MySQL.
    /// </summary>
    SqlServer,
}
