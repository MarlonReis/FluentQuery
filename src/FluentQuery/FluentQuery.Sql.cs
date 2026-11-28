#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Numerics;
using System.Text.RegularExpressions;

namespace FluentQuery
{
    // =====================================================================
    // Recursos SQL/LINQ avançados do FluentQuery.
    // Requer .NET 7+ / C# 11 (agregações numéricas usam matemática genérica: INumber<T>).
    // =====================================================================

    /// <summary>Posição dos nulos na ordenação (NULLS FIRST / NULLS LAST).</summary>
    public enum NullOrdering
    {
        /// <summary>Nulos primeiro no crescente e por último no decrescente (SQL Server).</summary>
        Default,
        First,
        Last
    }

    internal static class KeyComparer
    {
        public static bool NullsFirst(NullOrdering nulls, bool descending) => nulls switch
        {
            NullOrdering.First => true,
            NullOrdering.Last => false,
            _ => !descending
        };

        public static int Compare<TKey>(Maybe<TKey> x, Maybe<TKey> y, bool descending, bool nullsFirst)
        {
            var xNull = x.IsNullOrMissing;
            var yNull = y.IsNullOrMissing;

            if (xNull || yNull)
            {
                if (xNull && yNull) return 0;
                return xNull == nullsFirst ? -1 : 1;
            }

            return descending
                ? Comparers<TKey>.Default.Compare(y.Value, x.Value)
                : Comparers<TKey>.Default.Compare(x.Value, y.Value);
        }
    }

    // =====================================================================
    // Query<T>: NOT, EXISTS, agregações, JOIN, conjuntos, GROUP BY, janelas
    // =====================================================================

    public sealed partial class Query<T>
    {
        // ------------------------------ NOT (grupo) -----------------------

        /// <summary>AND NOT ( ... )</summary>
        public Query<T> AndNotGroup(Func<Query<T>, Query<T>> build) => CombineNotGroup(LogicalOperator.And, build);

        /// <summary>OR NOT ( ... )</summary>
        public Query<T> OrNotGroup(Func<Query<T>, Query<T>> build) => CombineNotGroup(LogicalOperator.Or, build);

        private Query<T> CombineNotGroup(LogicalOperator op, Func<Query<T>, Query<T>> build)
        {
            if (build is null) throw new ArgumentNullException(nameof(build));

            var group = build(new Query<T>(Array.Empty<T>()));

            return group._state.Predicate is { } predicate
                ? Combine(op, x => !predicate(x))
                : this;
        }

        // ----------------------- EXISTS / NOT EXISTS ----------------------
        // Subconsulta correlacionada: recebe o item atual e devolve uma sequência.
        //   .WhereExists(f => vendas.AsQuery().Where(v => v.FuncionarioId).EqualTo(f.Id))

        public Query<T> WhereExists<TOther>(Func<T, IEnumerable<TOther>> subquery)
            => Combine(LogicalOperator.And, x => Guard(subquery)(x).Any());

        public Query<T> WhereNotExists<TOther>(Func<T, IEnumerable<TOther>> subquery)
            => Combine(LogicalOperator.And, x => !Guard(subquery)(x).Any());

        public Query<T> OrExists<TOther>(Func<T, IEnumerable<TOther>> subquery)
            => Combine(LogicalOperator.Or, x => Guard(subquery)(x).Any());

        public Query<T> OrNotExists<TOther>(Func<T, IEnumerable<TOther>> subquery)
            => Combine(LogicalOperator.Or, x => !Guard(subquery)(x).Any());

        private static Func<T, IEnumerable<TOther>> Guard<TOther>(Func<T, IEnumerable<TOther>> subquery)
            => subquery ?? throw new ArgumentNullException(nameof(subquery));

        // ---------------------------- AGREGAÇÕES --------------------------
        // Seguem o SQL: valores nulos/ausentes são ignorados.

        /// <summary>SUM(col). Devolve zero quando não há valores.</summary>
        public TNumber Sum<TNumber>(Expression<Func<T, TNumber>> column) where TNumber : struct, INumber<TNumber>
            => Total(NumbersOf(column));

        public TNumber Sum<TNumber>(Expression<Func<T, TNumber?>> column) where TNumber : struct, INumber<TNumber>
            => Total(NumbersOf(column));

        /// <summary>
        /// AVG(col) no mesmo tipo da coluna (decimal e double mantêm a precisão; em inteiros a divisão é
        /// inteira, como no T-SQL). Devolve null quando não há valores.
        /// </summary>
        public TNumber? Average<TNumber>(Expression<Func<T, TNumber>> column) where TNumber : struct, INumber<TNumber>
            => Mean(NumbersOf(column));

        public TNumber? Average<TNumber>(Expression<Func<T, TNumber?>> column) where TNumber : struct, INumber<TNumber>
            => Mean(NumbersOf(column));

        /// <summary>AVG(col) como double (média fracionária também para inteiros).</summary>
        public double? AverageAsDouble<TNumber>(Expression<Func<T, TNumber>> column) where TNumber : struct, INumber<TNumber>
            => MeanAsDouble(NumbersOf(column));

        public double? AverageAsDouble<TNumber>(Expression<Func<T, TNumber?>> column) where TNumber : struct, INumber<TNumber>
            => MeanAsDouble(NumbersOf(column));

        /// <summary>MIN(col): menor valor não nulo (HasValue = false quando não há valores).</summary>
        public Maybe<TProp> Min<TProp>(Expression<Func<T, TProp>> column) => Extreme(column, -1);

        /// <summary>MAX(col): maior valor não nulo (HasValue = false quando não há valores).</summary>
        public Maybe<TProp> Max<TProp>(Expression<Func<T, TProp>> column) => Extreme(column, 1);

        /// <summary>COUNT(col): conta apenas os valores não nulos.</summary>
        public int CountNotNull<TProp>(Expression<Func<T, TProp>> column)
        {
            var get = MemberPath.Compile(column);
            return AsEnumerable().Count(x => !get(x).IsNullOrMissing);
        }

        /// <summary>COUNT(DISTINCT col).</summary>
        public int CountDistinct<TProp>(Expression<Func<T, TProp>> column)
        {
            var get = MemberPath.Compile(column);

            return AsEnumerable()
                .Select(get)
                .Where(m => !m.IsNullOrMissing)
                .Select(m => m.Value)
                .Distinct()
                .Count();
        }

        private IEnumerable<TNumber> NumbersOf<TNumber>(Expression<Func<T, TNumber>> column)
            where TNumber : struct, INumber<TNumber>
        {
            var get = MemberPath.Compile(column);

            foreach (var item in AsEnumerable())
            {
                var value = get(item);
                if (!value.IsNullOrMissing) yield return value.Value;
            }
        }

        private IEnumerable<TNumber> NumbersOf<TNumber>(Expression<Func<T, TNumber?>> column)
            where TNumber : struct, INumber<TNumber>
        {
            var get = MemberPath.Compile(column);

            foreach (var item in AsEnumerable())
            {
                var value = get(item);
                if (!value.IsNullOrMissing) yield return value.Value.GetValueOrDefault();
            }
        }

        private static TNumber Total<TNumber>(IEnumerable<TNumber> numbers) where TNumber : struct, INumber<TNumber>
        {
            var total = TNumber.Zero;
            foreach (var n in numbers) total += n;
            return total;
        }

        private static TNumber? Mean<TNumber>(IEnumerable<TNumber> numbers) where TNumber : struct, INumber<TNumber>
        {
            var total = TNumber.Zero;
            long count = 0;

            foreach (var n in numbers)
            {
                total += n;
                count++;
            }

            return count == 0 ? null : total / TNumber.CreateChecked(count);
        }

        private static double? MeanAsDouble<TNumber>(IEnumerable<TNumber> numbers) where TNumber : struct, INumber<TNumber>
        {
            double total = 0;
            long count = 0;

            foreach (var n in numbers)
            {
                total += double.CreateChecked(n);
                count++;
            }

            return count == 0 ? null : total / count;
        }

        private Maybe<TProp> Extreme<TProp>(Expression<Func<T, TProp>> column, int direction)
        {
            var get = MemberPath.Compile(column);
            var best = Maybe<TProp>.None;

            foreach (var item in AsEnumerable())
            {
                var value = get(item);
                if (value.IsNullOrMissing) continue;

                if (!best.HasValue ||
                    Math.Sign(Comparers<TProp>.Default.Compare(value.Value, best.Value)) == direction)
                    best = value;
            }

            return best;
        }

        // ------------------------------- JOIN -----------------------------
        // Chaves nulas nunca se casam (como no SQL). Os seletores de chave e de resultado são
        // Func, então podem usar ?. normalmente.

        /// <summary>INNER JOIN.</summary>
        public Query<TResult> InnerJoin<TOther, TKey, TResult>(
            IEnumerable<TOther> other,
            Func<T, TKey> leftKey,
            Func<TOther, TKey> rightKey,
            Func<T, TOther, TResult> result)
            => new(AsEnumerable().Join(other, leftKey, rightKey, result));

        /// <summary>LEFT JOIN: itens sem correspondência chegam com o lado direito nulo.</summary>
        public Query<TResult> LeftJoin<TOther, TKey, TResult>(
            IEnumerable<TOther> other,
            Func<T, TKey> leftKey,
            Func<TOther, TKey> rightKey,
            Func<T, TOther?, TResult> result)
            => new(LeftJoinCore(other, leftKey, rightKey, result));

        /// <summary>RIGHT JOIN: itens da outra coleção sem correspondência chegam com o lado esquerdo nulo.</summary>
        public Query<TResult> RightJoin<TOther, TKey, TResult>(
            IEnumerable<TOther> other,
            Func<T, TKey> leftKey,
            Func<TOther, TKey> rightKey,
            Func<T?, TOther, TResult> result)
            => new(RightJoinCore(other, leftKey, rightKey, result));

        /// <summary>FULL OUTER JOIN.</summary>
        public Query<TResult> FullJoin<TOther, TKey, TResult>(
            IEnumerable<TOther> other,
            Func<T, TKey> leftKey,
            Func<TOther, TKey> rightKey,
            Func<T?, TOther?, TResult> result)
            => new(FullJoinCore(other, leftKey, rightKey, result));

        /// <summary>CROSS JOIN (produto cartesiano).</summary>
        public Query<TResult> CrossJoin<TOther, TResult>(
            IEnumerable<TOther> other,
            Func<T, TOther, TResult> result)
            => new(AsEnumerable().SelectMany(_ => other, result));

        private IEnumerable<TResult> LeftJoinCore<TOther, TKey, TResult>(
            IEnumerable<TOther> other, Func<T, TKey> leftKey, Func<TOther, TKey> rightKey,
            Func<T, TOther?, TResult> result)
        {
            var lookup = other.Where(o => rightKey(o) is not null).ToLookup(rightKey);

            foreach (var left in AsEnumerable())
            {
                var key = leftKey(left);
                var matched = false;

                if (key is not null)
                {
                    foreach (var right in lookup[key])
                    {
                        matched = true;
                        yield return result(left, right);
                    }
                }

                if (!matched) yield return result(left, default);
            }
        }

        private IEnumerable<TResult> RightJoinCore<TOther, TKey, TResult>(
            IEnumerable<TOther> other, Func<T, TKey> leftKey, Func<TOther, TKey> rightKey,
            Func<T?, TOther, TResult> result)
        {
            var lookup = AsEnumerable().Where(l => leftKey(l) is not null).ToLookup(leftKey);

            foreach (var right in other)
            {
                var key = rightKey(right);
                var matched = false;

                if (key is not null)
                {
                    foreach (var left in lookup[key])
                    {
                        matched = true;
                        yield return result(left, right);
                    }
                }

                if (!matched) yield return result(default, right);
            }
        }

        private IEnumerable<TResult> FullJoinCore<TOther, TKey, TResult>(
            IEnumerable<TOther> other, Func<T, TKey> leftKey, Func<TOther, TKey> rightKey,
            Func<T?, TOther?, TResult> result)
        {
            var rights = other
                .Select((item, index) => (Item: item, Index: index, Key: rightKey(item)))
                .ToList();

            var lookup = rights.Where(r => r.Key is not null).ToLookup(r => r.Key);
            var matchedRights = new HashSet<int>();

            foreach (var left in AsEnumerable())
            {
                var key = leftKey(left);
                var matched = false;

                if (key is not null)
                {
                    foreach (var right in lookup[key])
                    {
                        matched = true;
                        matchedRights.Add(right.Index);
                        yield return result(left, right.Item);
                    }
                }

                if (!matched) yield return result(left, default);
            }

            foreach (var right in rights)
            {
                if (!matchedRights.Contains(right.Index))
                    yield return result(default, right.Item);
            }
        }

        // ------------------------ OPERAÇÕES DE CONJUNTO -------------------
        // Aceitam qualquer IEnumerable<T>, inclusive outra Query<T>.

        /// <summary>UNION (sem duplicados).</summary>
        public Query<T> Union(IEnumerable<T> other) => new(AsEnumerable().Union(other));

        public Query<T> Union(IEnumerable<T> other, IEqualityComparer<T> comparer)
            => new(AsEnumerable().Union(other, comparer));

        /// <summary>UNION ALL (mantém duplicados).</summary>
        public Query<T> UnionAll(IEnumerable<T> other) => new(AsEnumerable().Concat(other));

        public Query<T> Intersect(IEnumerable<T> other) => new(AsEnumerable().Intersect(other));

        public Query<T> Intersect(IEnumerable<T> other, IEqualityComparer<T> comparer)
            => new(AsEnumerable().Intersect(other, comparer));

        public Query<T> Except(IEnumerable<T> other) => new(AsEnumerable().Except(other));

        public Query<T> Except(IEnumerable<T> other, IEqualityComparer<T> comparer)
            => new(AsEnumerable().Except(other, comparer));

        // ---------------- INSERT / DELETE EM MEMÓRIA (sem alterar a fonte) ---
        // Devolvem uma nova consulta. DELETE = filtre com Not()/AndNotGroup.

        public Query<T> Append(T item) => new(AsEnumerable().Append(item));

        public Query<T> Prepend(T item) => new(AsEnumerable().Prepend(item));

        // ------------------------------ GROUP BY --------------------------

        /// <summary>
        /// GROUP BY. Continue com Having(...), OrderBy(...) e Select(g => new { g.Key, Total = g.Sum(...) }).
        /// </summary>
        public GroupedQuery<TKey, T> GroupBy<TKey>(Func<T, TKey> keySelector)
        {
            if (keySelector is null) throw new ArgumentNullException(nameof(keySelector));
            return new GroupedQuery<TKey, T>(AsEnumerable().GroupBy(keySelector));
        }

        // ---------------------- OUTROS OPERADORES FLUENTES ----------------

        public Query<T> Reverse() => new(AsEnumerable().Reverse());

        public Query<T> TakeWhile(Func<T, bool> predicate) => new(AsEnumerable().TakeWhile(predicate));

        public Query<T> SkipWhile(Func<T, bool> predicate) => new(AsEnumerable().SkipWhile(predicate));

        public Query<T> TakeLast(int count) => new(AsEnumerable().TakeLast(count));

        public Query<T> SkipLast(int count) => new(AsEnumerable().SkipLast(count));

        /// <summary>DISTINCT por coluna: mantém o primeiro item de cada valor (nulos formam um grupo).</summary>
        public Query<T> DistinctBy<TProp>(Expression<Func<T, TProp>> column)
        {
            var get = MemberPath.Compile(column);

            return new(AsEnumerable().DistinctBy(x =>
            {
                var m = get(x);
                return (IsNull: m.IsNullOrMissing, Value: m.IsNullOrMissing ? default : m.Value);
            }));
        }

        public Query<TResult> OfType<TResult>() => new(AsEnumerable().OfType<TResult>());

        public Query<TResult> Cast<TResult>() => new(AsEnumerable().Cast<TResult>());

        public Query<T?> DefaultIfEmpty() => new(AsEnumerable().DefaultIfEmpty());

        /// <summary>Escape para qualquer operador do LINQ mantendo a cadeia fluente.</summary>
        public Query<TResult> Apply<TResult>(Func<IEnumerable<T>, IEnumerable<TResult>> transform)
        {
            if (transform is null) throw new ArgumentNullException(nameof(transform));
            return new(transform(AsEnumerable()));
        }

        // -------------------------- FUNÇÕES DE JANELA ---------------------
        // OVER (PARTITION BY partitionBy ORDER BY orderBy). Devolvem os itens na ordem original,
        // acompanhados do valor calculado. partitionBy é opcional (null = uma única partição).

        /// <summary>ROW_NUMBER() OVER (...).</summary>
        public Query<(T Item, int RowNumber)> WithRowNumber<TOrder>(
            Expression<Func<T, TOrder>> orderBy,
            Func<T, object?>? partitionBy = null,
            bool descending = false,
            NullOrdering nulls = NullOrdering.Default)
        {
            var w = BuildWindow(orderBy, partitionBy, descending, nulls);
            var values = new int[w.Items.Count];

            foreach (var part in w.Partitions)
                for (var p = 0; p < part.Length; p++)
                    values[part[p]] = p + 1;

            return new(Enumerable.Range(0, values.Length).Select(i => (w.Items[i], values[i])));
        }

        /// <summary>RANK() OVER (...): empates recebem o mesmo número e há saltos.</summary>
        public Query<(T Item, int Rank)> WithRank<TOrder>(
            Expression<Func<T, TOrder>> orderBy,
            Func<T, object?>? partitionBy = null,
            bool descending = false,
            NullOrdering nulls = NullOrdering.Default)
        {
            var w = BuildWindow(orderBy, partitionBy, descending, nulls);
            var values = new int[w.Items.Count];

            foreach (var part in w.Partitions)
            {
                var rank = 1;
                for (var p = 0; p < part.Length; p++)
                {
                    if (p > 0 && !w.Tie(part[p - 1], part[p])) rank = p + 1;
                    values[part[p]] = rank;
                }
            }

            return new(Enumerable.Range(0, values.Length).Select(i => (w.Items[i], values[i])));
        }

        /// <summary>DENSE_RANK() OVER (...): empates recebem o mesmo número, sem saltos.</summary>
        public Query<(T Item, int DenseRank)> WithDenseRank<TOrder>(
            Expression<Func<T, TOrder>> orderBy,
            Func<T, object?>? partitionBy = null,
            bool descending = false,
            NullOrdering nulls = NullOrdering.Default)
        {
            var w = BuildWindow(orderBy, partitionBy, descending, nulls);
            var values = new int[w.Items.Count];

            foreach (var part in w.Partitions)
            {
                var rank = 1;
                for (var p = 0; p < part.Length; p++)
                {
                    if (p > 0 && !w.Tie(part[p - 1], part[p])) rank++;
                    values[part[p]] = rank;
                }
            }

            return new(Enumerable.Range(0, values.Length).Select(i => (w.Items[i], values[i])));
        }

        /// <summary>LAG(valor, offset) OVER (...): valor da linha anterior (default quando não existe).</summary>
        public Query<(T Item, TValue? Value)> WithLag<TOrder, TValue>(
            Expression<Func<T, TOrder>> orderBy,
            Func<T, TValue> value,
            int offset = 1,
            Func<T, object?>? partitionBy = null,
            bool descending = false,
            NullOrdering nulls = NullOrdering.Default)
            => Shift(orderBy, value, -offset, partitionBy, descending, nulls);

        /// <summary>LEAD(valor, offset) OVER (...): valor da linha seguinte (default quando não existe).</summary>
        public Query<(T Item, TValue? Value)> WithLead<TOrder, TValue>(
            Expression<Func<T, TOrder>> orderBy,
            Func<T, TValue> value,
            int offset = 1,
            Func<T, object?>? partitionBy = null,
            bool descending = false,
            NullOrdering nulls = NullOrdering.Default)
            => Shift(orderBy, value, offset, partitionBy, descending, nulls);

        /// <summary>SUM(valor) OVER (PARTITION BY ... ORDER BY ... ROWS UNBOUNDED PRECEDING).</summary>
        public Query<(T Item, TNumber Total)> WithRunningTotal<TOrder, TNumber>(
            Expression<Func<T, TOrder>> orderBy,
            Func<T, TNumber> value,
            Func<T, object?>? partitionBy = null,
            bool descending = false,
            NullOrdering nulls = NullOrdering.Default)
            where TNumber : INumber<TNumber>
        {
            var w = BuildWindow(orderBy, partitionBy, descending, nulls);
            var values = new TNumber[w.Items.Count];

            foreach (var part in w.Partitions)
            {
                var total = TNumber.Zero;
                foreach (var index in part)
                {
                    total += value(w.Items[index]);
                    values[index] = total;
                }
            }

            return new(Enumerable.Range(0, values.Length).Select(i => (w.Items[i], values[i])));
        }

        private Query<(T Item, TValue? Value)> Shift<TOrder, TValue>(
            Expression<Func<T, TOrder>> orderBy,
            Func<T, TValue> value,
            int shift,
            Func<T, object?>? partitionBy,
            bool descending,
            NullOrdering nulls)
        {
            var w = BuildWindow(orderBy, partitionBy, descending, nulls);
            var values = new TValue?[w.Items.Count];

            foreach (var part in w.Partitions)
            {
                for (var p = 0; p < part.Length; p++)
                {
                    var q = p + shift;
                    values[part[p]] = q >= 0 && q < part.Length ? value(w.Items[part[q]]) : default;
                }
            }

            return new(Enumerable.Range(0, values.Length).Select(i => (w.Items[i], values[i])));
        }

        private sealed class WindowData<TOrder>
        {
            private readonly Maybe<TOrder>[] _keys;

            public WindowData(List<T> items, Maybe<TOrder>[] keys, List<int[]> partitions)
            {
                Items = items;
                _keys = keys;
                Partitions = partitions;
            }

            public List<T> Items { get; }

            public List<int[]> Partitions { get; }

            public bool Tie(int a, int b) => KeyComparer.Compare(_keys[a], _keys[b], false, true) == 0;
        }

        private WindowData<TOrder> BuildWindow<TOrder>(
            Expression<Func<T, TOrder>> orderBy,
            Func<T, object?>? partitionBy,
            bool descending,
            NullOrdering nulls)
        {
            if (orderBy is null) throw new ArgumentNullException(nameof(orderBy));

            var items = AsEnumerable().ToList();
            var get = MemberPath.Compile(orderBy);
            var keys = items.Select(get).ToArray();
            var nullsFirst = KeyComparer.NullsFirst(nulls, descending);
            var comparer = Comparer<int>.Create((a, b) => KeyComparer.Compare(keys[a], keys[b], descending, nullsFirst));

            var partitions = Enumerable.Range(0, items.Count)
                .GroupBy(i => partitionBy is null ? null : partitionBy(items[i]))
                .Select(g => g.OrderBy(i => i, comparer).ToArray())
                .ToList();

            return new WindowData<TOrder>(items, keys, partitions);
        }
    }

    // =====================================================================
    // GroupedQuery: GROUP BY ... HAVING ... ORDER BY ... SELECT
    // =====================================================================

    public sealed class GroupedQuery<TKey, T> : IEnumerable<IGrouping<TKey, T>>
    {
        private readonly IEnumerable<IGrouping<TKey, T>> _groups;
        private readonly IReadOnlyList<Comparison<IGrouping<TKey, T>>> _orderings;
        private readonly int _skip;
        private readonly int? _take;

        internal GroupedQuery(IEnumerable<IGrouping<TKey, T>> groups)
            : this(groups, Array.Empty<Comparison<IGrouping<TKey, T>>>(), 0, null)
        {
        }

        private GroupedQuery(
            IEnumerable<IGrouping<TKey, T>> groups,
            IReadOnlyList<Comparison<IGrouping<TKey, T>>> orderings,
            int skip,
            int? take)
        {
            _groups = groups;
            _orderings = orderings;
            _skip = skip;
            _take = take;
        }

        /// <summary>HAVING: filtra os grupos. Ex.: .Having(g => g.Count() > 1).</summary>
        public GroupedQuery<TKey, T> Having(Func<IGrouping<TKey, T>, bool> predicate)
        {
            if (predicate is null) throw new ArgumentNullException(nameof(predicate));
            return new(_groups.Where(predicate), _orderings, _skip, _take);
        }

        /// <summary>ORDER BY sobre o grupo (por exemplo, .OrderByDescending(g => g.Count())). Acumula.</summary>
        public GroupedQuery<TKey, T> OrderBy<TOrder>(Func<IGrouping<TKey, T>, TOrder> selector)
            => AddOrdering(selector, descending: false);

        public GroupedQuery<TKey, T> OrderByDescending<TOrder>(Func<IGrouping<TKey, T>, TOrder> selector)
            => AddOrdering(selector, descending: true);

        public GroupedQuery<TKey, T> Skip(int count) => new(_groups, _orderings, count, _take);

        public GroupedQuery<TKey, T> Take(int count) => new(_groups, _orderings, _skip, count);

        /// <summary>
        /// SELECT sobre os grupos. Use as funções do LINQ para agregar:
        /// .Select(g => new { g.Key, Total = g.Sum(x => x.Valor), Qtde = g.Count() }).
        /// Devolve uma Query&lt;TResult&gt;, que pode continuar com Where, OrderBy, Take etc.
        /// </summary>
        public Query<TResult> Select<TResult>(Func<IGrouping<TKey, T>, TResult> projection)
        {
            if (projection is null) throw new ArgumentNullException(nameof(projection));
            return new Query<TResult>(Execute().Select(projection));
        }

        public List<IGrouping<TKey, T>> ToList() => Execute().ToList();

        public int Count() => Execute().Count();

        public IEnumerator<IGrouping<TKey, T>> GetEnumerator() => Execute().GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private GroupedQuery<TKey, T> AddOrdering<TOrder>(Func<IGrouping<TKey, T>, TOrder> selector, bool descending)
        {
            if (selector is null) throw new ArgumentNullException(nameof(selector));

            Comparison<IGrouping<TKey, T>> comparison = descending
                ? (a, b) => Comparers<TOrder>.Default.Compare(selector(b), selector(a))
                : (a, b) => Comparers<TOrder>.Default.Compare(selector(a), selector(b));

            return new(_groups, _orderings.Append(comparison).ToArray(), _skip, _take);
        }

        private IEnumerable<IGrouping<TKey, T>> Execute()
        {
            var result = _groups;

            if (_orderings.Count > 0)
                result = result.OrderBy(g => g, Comparer<IGrouping<TKey, T>>.Create(CompareAll));

            if (_skip > 0) result = result.Skip(_skip);
            if (_take is { } take) result = result.Take(take);

            return result;
        }

        private int CompareAll(IGrouping<TKey, T> a, IGrouping<TKey, T> b)
        {
            foreach (var comparison in _orderings)
            {
                var r = comparison(a, b);
                if (r != 0) return r;
            }

            return 0;
        }
    }

    // =====================================================================
    // CASE WHEN ... THEN ... ELSE ... END (para usar dentro de Select)
    //
    //   var faixa = Case.Of<Funcionario, string>()
    //       .When(f => f.Salario >= 10000m, "Alta")
    //       .WhenQuery(q => q.Where(f => f.Salario).Between(5000m, 9999.99m), "Média")
    //       .Else("Baixa");
    //
    //   lista.AsQuery().Select(f => new { f.Nome, Faixa = faixa(f) });
    // =====================================================================

    public static class Case
    {
        public static CaseExpression<T, TResult> Of<T, TResult>() => new();
    }

    public sealed class CaseExpression<T, TResult>
    {
        private readonly IReadOnlyList<(Func<T, bool> Condition, TResult Value)> _branches;

        internal CaseExpression() => _branches = Array.Empty<(Func<T, bool>, TResult)>();

        private CaseExpression(IReadOnlyList<(Func<T, bool> Condition, TResult Value)> branches) => _branches = branches;

        /// <summary>WHEN condição THEN valor (condição livre em C#).</summary>
        public CaseExpression<T, TResult> When(Func<T, bool> condition, TResult then)
        {
            if (condition is null) throw new ArgumentNullException(nameof(condition));
            return new(_branches.Append((condition, then)).ToArray());
        }

        /// <summary>WHEN condição THEN valor, usando os operadores do FluentQuery (Where/EqualTo/Like...).</summary>
        public CaseExpression<T, TResult> WhenQuery(Func<Query<T>, Query<T>> build, TResult then)
        {
            if (build is null) throw new ArgumentNullException(nameof(build));

            var query = build(new Query<T>(Array.Empty<T>()));
            return When(query.ToPredicate(), then);
        }

        /// <summary>ELSE valor: encerra o CASE e devolve a função para usar no Select.</summary>
        public Func<T, TResult> Else(TResult otherwise)
        {
            var branches = _branches.ToArray();

            return x =>
            {
                foreach (var (condition, value) in branches)
                    if (condition(x)) return value;

                return otherwise;
            };
        }

        /// <summary>Encerra o CASE sem ELSE (sem correspondência devolve o valor padrão/nulo).</summary>
        public Func<T, TResult?> End()
        {
            var branches = _branches.ToArray();

            return x =>
            {
                foreach (var (condition, value) in branches)
                    if (condition(x)) return value;

                return default;
            };
        }
    }

    public sealed partial class Query<T>
    {
        /// <summary>Predicado acumulado da consulta (verdadeiro para tudo quando não há condições).</summary>
        internal Func<T, bool> ToPredicate() => _state.Predicate ?? (_ => true);
    }

    // =====================================================================
    // COALESCE
    // =====================================================================

    public static partial class Query
    {
        /// <summary>COALESCE(col1, col2, ...): primeiro valor não nulo entre as colunas.</summary>
        public static Maybe<TProp> Coalesce<T, TProp>(T item, params Expression<Func<T, TProp>>[] columns)
        {
            var result = Maybe<TProp>.None;

            foreach (var column in columns)
            {
                result = result.Or(MemberPath.Compile(column)(item));
                if (!result.IsNullOrMissing) break;
            }

            return result;
        }
    }

    // =====================================================================
    // Operadores extras para Condition (funções de texto, data e lógico)
    // =====================================================================

    public static class BoolConditionExtensions
    {
        /// <summary>Aceita uma expressão booleana: Where(e => e.Idade > 18).IsTrue().</summary>
        public static Query<T> IsTrue<T>(this Condition<T, bool> condition) => condition.Satisfies(v => v);

        public static Query<T> IsFalse<T>(this Condition<T, bool> condition) => condition.Satisfies(v => !v);
    }

    public static class TextConditionExtensions
    {
        /// <summary>Expressão regular (REGEXP).</summary>
        public static Query<T> Matches<T>(
            this Condition<T, string> condition,
            string pattern,
            RegexOptions options = RegexOptions.None)
        {
            if (pattern is null) throw new ArgumentNullException(nameof(pattern));

            var regex = new Regex(pattern, options | RegexOptions.CultureInvariant);
            return condition.Satisfies(regex.IsMatch);
        }

        public static Query<T> IsEmpty<T>(this Condition<T, string> condition)
            => condition.Satisfies(v => v.Length == 0);

        public static Query<T> LengthBetween<T>(this Condition<T, string> condition, int min, int max)
            => condition.Satisfies(v => v.Length >= min && v.Length <= max);
    }

    public static class DateConditionExtensions
    {
        public static Query<T> InYear<T>(this Condition<T, DateTime> condition, int year)
            => condition.Satisfies(d => d.Year == year);

        public static Query<T> InMonth<T>(this Condition<T, DateTime> condition, int year, int month)
            => condition.Satisfies(d => d.Year == year && d.Month == month);

        public static Query<T> OnDate<T>(this Condition<T, DateTime> condition, DateTime date)
            => condition.Satisfies(d => d.Date == date.Date);

        public static Query<T> InThePast<T>(this Condition<T, DateTime> condition)
            => condition.Satisfies(d => d < DateTime.Now);

        public static Query<T> InTheFuture<T>(this Condition<T, DateTime> condition)
            => condition.Satisfies(d => d > DateTime.Now);
    }
}