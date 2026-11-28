using System;
using System.Collections.Generic;
using System.Linq;

namespace FluentQuery.Internal.Ordering;

/// <summary>Um critério de ORDER BY. A ordenação é estável (empates mantêm a ordem de entrada).</summary>
/// <typeparam name="T">Tipo das linhas.</typeparam>
internal interface IOrderingSpecification<T>
{
    IOrderedEnumerable<T> OrderFirst(IEnumerable<T> rows);

    IOrderedEnumerable<T> OrderNext(IOrderedEnumerable<T> rows);

    string Describe();
}
