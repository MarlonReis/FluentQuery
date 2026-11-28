using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary>Nó da árvore de predicados do WHERE.</summary>
/// <typeparam name="T">Tipo da linha.</typeparam>
internal interface IPredicate<in T>
{
    bool Evaluate(T row);

    string Describe();
}
