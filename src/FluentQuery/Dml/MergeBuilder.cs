using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using FluentQuery.Internal.Dml;

namespace FluentQuery;

/// <summary>
/// Monta um <c>MERGE INTO destino USING origem ON chave</c>. É imutável: cada <c>When...</c> devolve um novo
/// construtor; nada é executado até <see cref="Execute"/>.
/// </summary>
/// <remarks>
/// <para>Semântica do padrão SQL (como no PostgreSQL 15+ e no SQL Server):</para>
/// <list type="bullet">
/// <item>Uma linha de destino casa com as linhas de origem de mesma chave; chaves nulas nunca casam (<c>NULL = NULL</c> não é <c>TRUE</c>).</item>
/// <item>Em cada grupo (<c>MATCHED</c>, <c>NOT MATCHED</c>, <c>NOT MATCHED BY SOURCE</c>), as cláusulas são testadas na ordem declarada e a primeira cuja condição é verdadeira decide a ação; sem cláusula aplicável, nada acontece.</item>
/// <item>Se uma linha de destino seria atualizada ou excluída por mais de uma linha de origem, o comando falha com <see cref="InvalidOperationException"/> e nada é produzido.</item>
/// <item>Linhas inseridas pelo próprio <c>MERGE</c> não participam do casamento.</item>
/// </list>
/// </remarks>
/// <example>
/// <code>
/// var resultado = Query.From(estoque)
///     .Merge(entrada, e =&gt; e.Sku, n =&gt; n.Sku)
///     .WhenMatchedDelete((e, n) =&gt; n.Quantidade == 0)
///     .WhenMatchedUpdate((e, n) =&gt; e with { Quantidade = n.Quantidade })
///     .WhenNotMatchedInsert(n =&gt; new Item(n.Sku, n.Quantidade))
///     .Execute();
/// </code>
/// </example>
/// <typeparam name="T">Tipo das linhas do destino.</typeparam>
/// <typeparam name="TSource">Tipo das linhas da origem.</typeparam>
/// <typeparam name="TKey">Tipo da chave do <c>ON</c>.</typeparam>
[DebuggerDisplay("{ToString(),nq}")]
public sealed class MergeBuilder<T, TSource, TKey>
{
    private readonly Query<T> _target;
    private readonly IEnumerable<TSource> _source;
    private readonly Func<T, TKey> _targetKey;
    private readonly Func<TSource, TKey> _sourceKey;
    private readonly IEqualityComparer<TKey> _comparer;
    private readonly MergeClauses<T, TSource> _clauses;

    internal MergeBuilder(Query<T> target, IEnumerable<TSource> source, Func<T, TKey> targetKey, Func<TSource, TKey> sourceKey, IEqualityComparer<TKey> comparer)
        : this(target, source, targetKey, sourceKey, comparer, MergeClauses<T, TSource>.Empty)
    {
    }

    private MergeBuilder(Query<T> target, IEnumerable<TSource> source, Func<T, TKey> targetKey, Func<TSource, TKey> sourceKey, IEqualityComparer<TKey> comparer, MergeClauses<T, TSource> clauses)
    {
        _target = target;
        _source = source;
        _targetKey = targetKey;
        _sourceKey = sourceKey;
        _comparer = comparer;
        _clauses = clauses;
    }

    /// <summary><c>WHEN MATCHED THEN UPDATE</c>.</summary>
    /// <param name="update">Nova linha a partir da linha de destino e da de origem (por exemplo, <c>(t, s) =&gt; t with { ... }</c>).</param>
    /// <returns>Novo construtor.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="update"/> é nulo.</exception>
    public MergeBuilder<T, TSource, TKey> WhenMatchedUpdate(Func<T, TSource, T> update) => WhenMatchedUpdate(static (_, _) => true, update);

    /// <summary><c>WHEN MATCHED AND condição THEN UPDATE</c>.</summary>
    /// <param name="condition">Condição adicional sobre o par destino/origem.</param>
    /// <param name="update">Nova linha a partir da linha de destino e da de origem.</param>
    /// <returns>Novo construtor.</returns>
    /// <exception cref="ArgumentNullException">Quando algum argumento é nulo.</exception>
    public MergeBuilder<T, TSource, TKey> WhenMatchedUpdate(Func<T, TSource, bool> condition, Func<T, TSource, T> update)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(update);
        return With(_clauses with { Matched = [.. _clauses.Matched, new(condition, update)] });
    }

    /// <summary><c>WHEN MATCHED THEN DELETE</c>.</summary>
    /// <returns>Novo construtor.</returns>
    public MergeBuilder<T, TSource, TKey> WhenMatchedDelete() => WhenMatchedDelete(static (_, _) => true);

    /// <summary><c>WHEN MATCHED AND condição THEN DELETE</c>.</summary>
    /// <param name="condition">Condição adicional sobre o par destino/origem.</param>
    /// <returns>Novo construtor.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public MergeBuilder<T, TSource, TKey> WhenMatchedDelete(Func<T, TSource, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return With(_clauses with { Matched = [.. _clauses.Matched, new(condition, null)] });
    }

    /// <summary><c>WHEN NOT MATCHED THEN INSERT</c>: insere uma linha para cada linha de origem sem par no destino.</summary>
    /// <param name="insert">Linha a inserir a partir da linha de origem.</param>
    /// <returns>Novo construtor.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="insert"/> é nulo.</exception>
    public MergeBuilder<T, TSource, TKey> WhenNotMatchedInsert(Func<TSource, T> insert) => WhenNotMatchedInsert(static _ => true, insert);

    /// <summary><c>WHEN NOT MATCHED AND condição THEN INSERT</c>.</summary>
    /// <param name="condition">Condição sobre a linha de origem.</param>
    /// <param name="insert">Linha a inserir a partir da linha de origem.</param>
    /// <returns>Novo construtor.</returns>
    /// <exception cref="ArgumentNullException">Quando algum argumento é nulo.</exception>
    public MergeBuilder<T, TSource, TKey> WhenNotMatchedInsert(Func<TSource, bool> condition, Func<TSource, T> insert)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(insert);
        return With(_clauses with { NotMatched = [.. _clauses.NotMatched, new(condition, insert)] });
    }

    /// <summary><c>WHEN NOT MATCHED BY SOURCE THEN UPDATE</c>: atualiza as linhas de destino sem par na origem.</summary>
    /// <param name="update">Nova linha a partir da linha de destino.</param>
    /// <returns>Novo construtor.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="update"/> é nulo.</exception>
    public MergeBuilder<T, TSource, TKey> WhenNotMatchedBySourceUpdate(Func<T, T> update) => WhenNotMatchedBySourceUpdate(static _ => true, update);

    /// <summary><c>WHEN NOT MATCHED BY SOURCE AND condição THEN UPDATE</c>.</summary>
    /// <param name="condition">Condição sobre a linha de destino.</param>
    /// <param name="update">Nova linha a partir da linha de destino.</param>
    /// <returns>Novo construtor.</returns>
    /// <exception cref="ArgumentNullException">Quando algum argumento é nulo.</exception>
    public MergeBuilder<T, TSource, TKey> WhenNotMatchedBySourceUpdate(Func<T, bool> condition, Func<T, T> update)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(update);
        return With(_clauses with { NotMatchedBySource = [.. _clauses.NotMatchedBySource, new(condition, update)] });
    }

    /// <summary><c>WHEN NOT MATCHED BY SOURCE THEN DELETE</c>: exclui as linhas de destino sem par na origem (sincronização completa).</summary>
    /// <returns>Novo construtor.</returns>
    public MergeBuilder<T, TSource, TKey> WhenNotMatchedBySourceDelete() => WhenNotMatchedBySourceDelete(static _ => true);

    /// <summary><c>WHEN NOT MATCHED BY SOURCE AND condição THEN DELETE</c>.</summary>
    /// <param name="condition">Condição sobre a linha de destino.</param>
    /// <returns>Novo construtor.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="condition"/> é nulo.</exception>
    public MergeBuilder<T, TSource, TKey> WhenNotMatchedBySourceDelete(Func<T, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return With(_clauses with { NotMatchedBySource = [.. _clauses.NotMatchedBySource, new(condition, null)] });
    }

    /// <summary>Executa o <c>MERGE</c>: lê o destino e a origem neste momento (instantâneo) e não altera nenhum dos dois.</summary>
    /// <returns>A nova tabela e as linhas inseridas, atualizadas e excluídas.</returns>
    /// <exception cref="InvalidOperationException">Quando uma linha de destino seria afetada por mais de uma linha de origem.</exception>
    public DmlResult<T> Execute()
        => new MergeEngine<T, TSource, TKey>([.. _source], _targetKey, _sourceKey, _comparer, _clauses).Execute([.. _target], _target.Options);

    /// <summary>Descreve o comando em sintaxe SQL (sem executá-lo).</summary>
    /// <returns>Por exemplo, <c>MERGE INTO (SELECT * FROM Item) USING Entrada ON chave WHEN MATCHED THEN UPDATE</c>.</returns>
    public override string ToString()
    {
        IEnumerable<string> clauses =
        [
            .. _clauses.Matched.Select(c => c.Describe()),
            .. _clauses.NotMatched.Select(_ => NotMatchedClause<T, TSource>.Describe()),
            .. _clauses.NotMatchedBySource.Select(c => c.Describe()),
        ];
        return string.Join(" ", clauses.Prepend("MERGE INTO (" + _target + ") USING " + typeof(TSource).Name + " ON chave"));
    }

    private MergeBuilder<T, TSource, TKey> With(MergeClauses<T, TSource> clauses) => new(_target, _source, _targetKey, _sourceKey, _comparer, clauses);
}
