using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Materialization;

/// <summary>
/// Regras comuns a todos os mapas (ADR 0019, D3 e D4): chave nula é erro, chave repetida segue a
/// <see cref="DuplicateKeyPolicy"/>. Cada mapa fornece só o dicionário de montagem e o passo final.
/// </summary>
internal sealed class KeyedMaterializer<T, TKey, TValue, TCollection>(
    Func<T, TKey> keySelector,
    Func<T, TValue> valueSelector,
    DuplicateKeyPolicy duplicates,
    Func<MaterializationContext, IDictionary<TKey, TValue>> create,
    Func<IDictionary<TKey, TValue>, MaterializationContext, TCollection> build)
    : ICollectionMaterializer<T, TCollection>
{
    public static void Validate(Delegate keySelector, Delegate valueSelector, DuplicateKeyPolicy duplicates)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        ArgumentNullException.ThrowIfNull(valueSelector);
        if (duplicates is not (DuplicateKeyPolicy.Throw or DuplicateKeyPolicy.KeepFirst or DuplicateKeyPolicy.KeepLast))
        {
            throw new ArgumentOutOfRangeException(nameof(duplicates), duplicates, "Use DuplicateKeyPolicy.Throw, KeepFirst ou KeepLast.");
        }
    }

    public TCollection Materialize(IEnumerable<T> rows, MaterializationContext context)
    {
        var target = create(context);
        long row = 0;
        foreach (var item in rows)
        {
            row++;
            var key = keySelector(item) ?? throw new NullKeyException(row);
            Add(target, key, valueSelector(item), row);
        }

        return build(target, context);
    }

    private void Add(IDictionary<TKey, TValue> target, TKey key, TValue value, long row)
    {
        if (duplicates == DuplicateKeyPolicy.KeepLast)
        {
            target[key] = value;
        }
        else if (!target.TryAdd(key, value) && duplicates == DuplicateKeyPolicy.Throw)
        {
            throw new DuplicateKeyException(KeyText.Of(key), row);
        }
    }
}
