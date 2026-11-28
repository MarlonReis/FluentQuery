using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace FluentQuery;

/// <summary>
/// Regras de chave de junção do SQL: uma chave nula, ou uma chave composta com qualquer parte nula,
/// nunca casa com nada (<c>NULL = NULL</c> é UNKNOWN).
/// </summary>
internal static class JoinKey
{
    // Cache dos membros de tipos anônimos (thread-safe; só cresce com tipos distintos usados como chave).
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> AnonymousMembers = new();

    public static bool CanMatch<TKey>(TKey key)
    {
        if (key is null)
        {
            return false;
        }

        if (key is ITuple tuple)
        {
            for (var i = 0; i < tuple.Length; i++)
            {
                if (tuple[i] is null)
                {
                    return false;
                }
            }

            return true;
        }

        var type = key.GetType();
        if (!IsAnonymous(type))
        {
            return true;
        }

        foreach (var property in AnonymousMembers.GetOrAdd(type, static t => t.GetProperties()))
        {
            if (property.GetValue(key) is null)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAnonymous(Type type)
        => type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false)
           && type.Name.Contains("AnonymousType", StringComparison.Ordinal);
}
