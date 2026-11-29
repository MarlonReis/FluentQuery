namespace FluentQuery.InPlace;

/// <summary>Contagens de um <c>UpsertInPlace</c>.</summary>
/// <param name="Inserted">Linhas inseridas (chave nova ou nula).</param>
/// <param name="Updated">Linhas existentes atualizadas por conflito de chave.</param>
public readonly record struct UpsertCounts(int Inserted, int Updated);
