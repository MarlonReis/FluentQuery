namespace FluentQuery;

/// <summary>Posição dos nulos na ordenação (<c>NULLS FIRST</c> / <c>NULLS LAST</c>).</summary>
public enum NullOrdering
{
    /// <summary>Nulos primeiro no crescente e por último no decrescente (SQL Server).</summary>
    Default,

    /// <summary><c>NULLS FIRST</c>: nulos sempre primeiro.</summary>
    First,

    /// <summary><c>NULLS LAST</c>: nulos sempre por último.</summary>
    Last,
}
