using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace FluentQuery.Internal.Joins;

/// <summary>
/// Regras de chave de junção do SQL: uma chave nula, ou uma chave composta com qualquer parte nula,
/// nunca casa com nada (<c>NULL = NULL</c> é UNKNOWN).
/// </summary>
internal static class JoinKey
{
    // Cache dos membros de tipos anônimos (thread-safe; só cresce com tipos distintos usados como chave).
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> AnonymousMembers = new();

    public static bool CanMatch<TKey>(TKey key) => key switch
    {
        null => false,
        ITuple tuple => !TupleHasNull(tuple),
        _ => !IsAnonymous(key.GetType()) || !AnonymousHasNull(key),
    };

    private static bool TupleHasNull(ITuple tuple)
    {
        for (var i = 0; i < tuple.Length; i++)
        {
            if (tuple[i] is null)
            {
                return true;
            }
        }

        return false;
    }

    private static bool AnonymousHasNull(object key)
    {
        foreach (var property in AnonymousMembers.GetOrAdd(key.GetType(), static t => t.GetProperties()))
        {
            if (property.GetValue(key) is null)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAnonymous(Type type)
        => type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)
           && type.Name.Contains("AnonymousType", StringComparison.Ordinal);
}
