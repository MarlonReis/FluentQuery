using System;
using System.Collections.Generic;

namespace FluentQuery.Internal.Predicates;

/// <summary><c>FALSE</c>: usado em comparações com <c>NULL</c> literal (nunca verdadeiras).</summary>
internal sealed class FalsePredicate<T>(string description) : IPredicate<T>
{
    public bool Evaluate(T row) => false;

    public string Describe() => description;
}
