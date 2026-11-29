namespace FluentQuery;

/// <summary>Uma linha alterada por <c>UPDATE</c>, <c>UPSERT</c> ou <c>MERGE</c>: o par <c>OLD</c>/<c>NEW</c> do <c>RETURNING</c>.</summary>
/// <typeparam name="T">Tipo das linhas.</typeparam>
/// <param name="Old">A linha como estava antes do comando.</param>
/// <param name="New">A linha como ficou depois do comando.</param>
public readonly record struct RowChange<T>(T Old, T New);
