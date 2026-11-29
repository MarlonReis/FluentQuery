using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using FluentQuery.Internal;
using FluentQuery.Internal.Ordering;
using FluentQuery.Internal.Predicates;

namespace FluentQuery;

/// <summary>
/// Consulta fluente, imutável e adiada sobre uma sequência em memória, com semântica de SQL.
/// </summary>
/// <remarks>
/// <para>
/// Cada método devolve uma <b>nova</b> consulta; a original não muda, então é seguro reutilizá-la
/// e compartilhá-la entre threads. Nada é executado até a consulta ser enumerada
/// (<c>foreach</c>, <c>ToList()</c>, <c>Count()</c>...).
/// </para>
/// <para>
/// <see cref="Query{T}"/> é uma fachada: cada grupo de operações (WHERE, ORDER BY, JOIN, agregações,
/// janelas...) fica em um arquivo <c>Query.*.cs</c> que delega a um componente interno próprio.
/// </para>
/// <para>
/// Atenção: <c>Where(e =&gt; e.Coluna)</c> recebe uma <b>coluna</b> e devolve um <see cref="Condition{T, TProp}"/>
/// (por exemplo, <c>.Where(e =&gt; e.Idade).GreaterThan(18)</c>). Para um predicado livre em C#, use
/// <see cref="Filter(Func{T, bool})"/> ou <c>.Where(e =&gt; e.Idade &gt; 18).IsTrue()</c>.
/// </para>
/// </remarks>
/// <typeparam name="T">Tipo das linhas.</typeparam>
[DebuggerDisplay("{ToString(),nq}")]
public sealed partial class Query<T> : IEnumerable<T>, IHasOptions
{
    private readonly QueryState<T> _state;

    internal Query(IEnumerable<T> source, FluentQueryOptions options, string? description = null)
        : this(QueryState<T>.From(source, description ?? typeof(T).Name, options))
    {
    }

    private Query(QueryState<T> state) => _state = state;

    /// <summary>Opções com que a consulta foi criada (herdadas pelas consultas derivadas).</summary>
    public FluentQueryOptions Options => _state.Options;

    // ------------------------------- WHERE -------------------------------

    /// <summary>WHERE coluna ...: inicia uma condição combinada com AND às anteriores.</summary>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <param name="column">Caminho da coluna (<c>e =&gt; e.A.B</c>); objetos intermediários nulos tornam o valor <c>NULL</c>.</param>
    /// <returns>Uma condição a completar com um operador (<c>EqualTo</c>, <c>Between</c>, <c>Like</c>...).</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="column"/> é nulo.</exception>
    public Condition<T, TProp> Where<TProp>(Expression<Func<T, TProp>> column) => NewCondition(LogicalOperator.And, Column(column));

    /// <summary>WHERE coluna ...: com uma coluna definida por <see cref="IColumnAccessor{T, TProp}"/>.</summary>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <param name="column">Coluna.</param>
    /// <returns>Uma condição a completar com um operador.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="column"/> é nulo.</exception>
    public Condition<T, TProp> Where<TProp>(IColumnAccessor<T, TProp> column)
    {
        ArgumentNullException.ThrowIfNull(column);
        return NewCondition(LogicalOperator.And, column);
    }

    /// <summary>AND coluna ...: inicia uma condição combinada com AND.</summary>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <param name="column">Caminho da coluna.</param>
    /// <returns>Uma condição a completar com um operador.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="column"/> é nulo.</exception>
    public Condition<T, TProp> And<TProp>(Expression<Func<T, TProp>> column) => NewCondition(LogicalOperator.And, Column(column));

    /// <summary>OR coluna ...: inicia uma condição combinada com OR.</summary>
    /// <typeparam name="TProp">Tipo da coluna.</typeparam>
    /// <param name="column">Caminho da coluna.</param>
    /// <returns>Uma condição a completar com um operador.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="column"/> é nulo.</exception>
    public Condition<T, TProp> Or<TProp>(Expression<Func<T, TProp>> column) => NewCondition(LogicalOperator.Or, Column(column));

    /// <summary>AND ( ... ): grupo de condições entre parênteses.</summary>
    /// <param name="build">Monta o grupo a partir de uma consulta vazia (use só condições dentro dele).</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="build"/> é nulo.</exception>
    public Query<T> AndGroup(Func<Query<T>, Query<T>> build) => CombineGroup(LogicalOperator.And, build, negate: false);

    /// <summary>OR ( ... ): grupo de condições entre parênteses.</summary>
    /// <param name="build">Monta o grupo a partir de uma consulta vazia.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="build"/> é nulo.</exception>
    public Query<T> OrGroup(Func<Query<T>, Query<T>> build) => CombineGroup(LogicalOperator.Or, build, negate: false);

    /// <summary>AND NOT ( ... ).</summary>
    /// <param name="build">Monta o grupo a partir de uma consulta vazia.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="build"/> é nulo.</exception>
    public Query<T> AndNotGroup(Func<Query<T>, Query<T>> build) => CombineGroup(LogicalOperator.And, build, negate: true);

    /// <summary>OR NOT ( ... ).</summary>
    /// <param name="build">Monta o grupo a partir de uma consulta vazia.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="build"/> é nulo.</exception>
    public Query<T> OrNotGroup(Func<Query<T>, Query<T>> build) => CombineGroup(LogicalOperator.Or, build, negate: true);

    /// <summary>Filtro livre em C# (AND predicado). Use quando a condição não é uma comparação de coluna.</summary>
    /// <param name="predicate">Predicado; pode usar <c>?.</c> normalmente.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="predicate"/> é nulo.</exception>
    public Query<T> Filter(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return Combine(LogicalOperator.And, new DelegatePredicate<T>(predicate, "<filtro C#>"));
    }

    // ------------------------------ ORDER BY ------------------------------

    /// <summary>ORDER BY coluna ASC. Substitui a ordenação anterior; use <c>ThenBy</c> para critérios adicionais.</summary>
    /// <typeparam name="TKey">Tipo da chave.</typeparam>
    /// <param name="column">Coluna de ordenação.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <param name="comparer">Comparador (COLLATE); padrão: ordinal para texto.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="column"/> é nulo.</exception>
    public Query<T> OrderBy<TKey>(Expression<Func<T, TKey>> column, NullOrdering nulls = NullOrdering.Default, IComparer<TKey>? comparer = null)
        => AddOrdering(column, descending: false, nulls, comparer, reset: true);

    /// <summary>ORDER BY coluna DESC. Substitui a ordenação anterior.</summary>
    /// <typeparam name="TKey">Tipo da chave.</typeparam>
    /// <param name="column">Coluna de ordenação.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <param name="comparer">Comparador (COLLATE).</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="column"/> é nulo.</exception>
    public Query<T> OrderByDescending<TKey>(Expression<Func<T, TKey>> column, NullOrdering nulls = NullOrdering.Default, IComparer<TKey>? comparer = null)
        => AddOrdering(column, descending: true, nulls, comparer, reset: true);

    /// <summary>Critério adicional de ORDER BY, ASC.</summary>
    /// <typeparam name="TKey">Tipo da chave.</typeparam>
    /// <param name="column">Coluna de ordenação.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <param name="comparer">Comparador (COLLATE).</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="column"/> é nulo.</exception>
    public Query<T> ThenBy<TKey>(Expression<Func<T, TKey>> column, NullOrdering nulls = NullOrdering.Default, IComparer<TKey>? comparer = null)
        => AddOrdering(column, descending: false, nulls, comparer, reset: false);

    /// <summary>Critério adicional de ORDER BY, DESC.</summary>
    /// <typeparam name="TKey">Tipo da chave.</typeparam>
    /// <param name="column">Coluna de ordenação.</param>
    /// <param name="nulls">Posição dos nulos.</param>
    /// <param name="comparer">Comparador (COLLATE).</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="column"/> é nulo.</exception>
    public Query<T> ThenByDescending<TKey>(Expression<Func<T, TKey>> column, NullOrdering nulls = NullOrdering.Default, IComparer<TKey>? comparer = null)
        => AddOrdering(column, descending: true, nulls, comparer, reset: false);

    // ----------------------------- PAGINAÇÃO ------------------------------

    /// <summary>OFFSET n: ignora as primeiras <paramref name="count"/> linhas.</summary>
    /// <param name="count">Quantidade (≥ 0).</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Quando <paramref name="count"/> é negativo.</exception>
    public Query<T> Skip(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        var state = _state.Take is null ? _state : _state.AsSubquery();
        return new(state with { Skip = state.Skip + count });
    }

    /// <summary>FETCH FIRST n ROWS ONLY / LIMIT n / TOP n.</summary>
    /// <param name="count">Quantidade máxima (≥ 0).</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Quando <paramref name="count"/> é negativo.</exception>
    public Query<T> Take(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        var take = _state.Take is { } current ? Math.Min(current, count) : count;
        return new(_state with { Take = take });
    }

    // ----------------------------- PROJEÇÃO -------------------------------

    /// <summary>SELECT expressão: projeta cada linha.</summary>
    /// <typeparam name="TResult">Tipo projetado (tipo anônimo, record, valor...).</typeparam>
    /// <param name="projection">Projeção.</param>
    /// <returns>Consulta sobre os valores projetados.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="projection"/> é nulo.</exception>
    public Query<TResult> Select<TResult>(Func<T, TResult> projection)
    {
        ArgumentNullException.ThrowIfNull(projection);
        return Derive(AsEnumerable().Select(projection), "SELECT");
    }

    /// <summary>Expande uma coleção de cada linha (CROSS JOIN LATERAL / UNNEST).</summary>
    /// <typeparam name="TResult">Tipo dos itens.</typeparam>
    /// <param name="collection">Coleção de cada linha; nula é tratada como vazia.</param>
    /// <returns>Consulta sobre os itens.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="collection"/> é nulo.</exception>
    public Query<TResult> SelectMany<TResult>(Func<T, IEnumerable<TResult>?> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        return Derive(AsEnumerable().SelectMany(x => collection(x) ?? []), "UNNEST");
    }

    /// <summary>FROM coleção aninhada: expande uma coleção por caminho null-safe (<c>e =&gt; e.A.Itens</c>).</summary>
    /// <typeparam name="TChild">Tipo dos itens.</typeparam>
    /// <param name="path">Caminho da coleção; caminho nulo é tratado como vazio.</param>
    /// <returns>Consulta sobre os itens.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="path"/> é nulo.</exception>
    public Query<TChild> FromNested<TChild>(Expression<Func<T, IEnumerable<TChild>?>> path)
    {
        var column = Column(path);
        return Derive(AsEnumerable().SelectMany(x => column.Get(x).GetValueOrDefault() ?? []), "UNNEST " + column.Name);
    }

    /// <summary>SELECT DISTINCT.</summary>
    /// <returns>Nova consulta sem linhas repetidas (mantém a primeira ocorrência).</returns>
    public Query<T> Distinct() => Derive(AsEnumerable().Distinct(Comparers<T>.Equality), "SELECT DISTINCT");

    /// <summary>SELECT DISTINCT com comparador de igualdade.</summary>
    /// <param name="comparer">Comparador.</param>
    /// <returns>Nova consulta.</returns>
    /// <exception cref="ArgumentNullException">Quando <paramref name="comparer"/> é nulo.</exception>
    public Query<T> Distinct(IEqualityComparer<T> comparer)
    {
        ArgumentNullException.ThrowIfNull(comparer);
        return Derive(AsEnumerable().Distinct(comparer), "SELECT DISTINCT");
    }

    // ----------------------------- EXECUÇÃO -------------------------------

    /// <summary>Executa a consulta (de forma adiada) e devolve as linhas.</summary>
    /// <returns>Sequência adiada com o resultado.</returns>
    public IEnumerable<T> AsEnumerable() => _state.Execute();

    /// <inheritdoc/>
    public IEnumerator<T> GetEnumerator() => AsEnumerable().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Descreve a consulta em sintaxe SQL (por exemplo, <c>SELECT * FROM Funcionario WHERE Idade &gt; 18 FETCH FIRST 10 ROWS ONLY</c>).</summary>
    /// <returns>Descrição da consulta (não a executa). Valores literais aparecem no texto.</returns>
    public override string ToString() => _state.Describe();

    // ---------------------------- INFRAESTRUTURA --------------------------

    internal Query<T> Combine(LogicalOperator op, IPredicate<T> predicate)
    {
        var state = _state.HasPaging ? _state.AsSubquery() : _state;
        return new(state with { Predicate = PredicateCombiner.Combine(state.Predicate, op, predicate) });
    }

    /// <summary>Cria uma consulta derivada (projeção, junção...) que herda as opções desta.</summary>
    internal Query<TResult> Derive<TResult>(IEnumerable<TResult> rows, string operation)
        => new(rows, _state.Options, "(" + operation + " " + _state.Describe() + ")");

    internal IColumnAccessor<T, TProp> Column<TProp>(Expression<Func<T, TProp>> column)
        => ColumnAccessor<T, TProp>.Create(column, _state.Options);

    internal Func<T, bool> ToPredicate() => PredicateCombiner.ToFunc(_state.Predicate);

    internal IPredicate<T>? Predicate => _state.Predicate;

    private Condition<T, TProp> NewCondition<TProp>(LogicalOperator op, IColumnAccessor<T, TProp> column) => new(this, op, column);

    private Query<T> CombineGroup(LogicalOperator op, Func<Query<T>, Query<T>> build, bool negate)
    {
        ArgumentNullException.ThrowIfNull(build);
        var group = build(Empty());

        if (group._state.Predicate is not { } predicate)
        {
            return this;
        }

        return Combine(op, negate ? new NotPredicate<T>(predicate) : new GroupPredicate<T>(predicate));
    }

    /// <summary>
    /// Monta uma condição isolada (FILTER, WHERE de DML...) a partir de uma consulta vazia e valida que
    /// o construtor só acrescentou condições: ORDER BY, paginação ou projeção não têm sentido ali.
    /// </summary>
    /// <returns>O predicado montado, ou <see langword="null"/> quando nenhuma condição foi acrescentada (sempre TRUE).</returns>
    internal IPredicate<T>? BuildCondition(Func<Query<T>, Query<T>> build, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(build, parameterName);
        var empty = Empty();
        var built = build(empty) ?? throw new ArgumentException("O construtor da condição devolveu null.", parameterName);

        if (!ReferenceEquals(built._state.Source, empty._state.Source) || built._state.Orderings.Count > 0 || built._state.HasPaging)
        {
            throw new ArgumentException(
                "O construtor da condição só pode usar Where, And, Or, Filter e grupos; ORDER BY, paginação e projeções não são permitidos.",
                parameterName);
        }

        return built._state.Predicate;
    }

    /// <summary>Consulta vazia com as mesmas opções, usada para montar grupos e condições.</summary>
    internal Query<T> Empty() => new([], _state.Options);

    private Query<T> AddOrdering<TKey>(Expression<Func<T, TKey>> column, bool descending, NullOrdering nulls, IComparer<TKey>? comparer, bool reset)
    {
        var ordering = new ColumnOrdering<T, TKey>(Column(column), descending, nulls, comparer);
        var state = _state.HasPaging ? _state.AsSubquery() : _state;
        IReadOnlyList<IOrderingSpecification<T>> orderings = reset ? [ordering] : [.. state.Orderings, ordering];
        return new(state with { Orderings = orderings });
    }
}
