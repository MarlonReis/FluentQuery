using System.Linq;
using Xunit;

namespace FluentQuery.Tests;

public class JoinTests
{
    private static Query<Funcionario> Q => Dados.Funcionarios.AsQuery();

    [Fact]
    public void InnerJoin_NullKeysNeverMatch()
    {
        var r = Q.InnerJoin(Dados.Vendas, f => (int?)f.Id, v => v.FuncionarioId, (f, v) => (f.Id, v.Id)).ToArray();
        Assert.Equal([(1, 1), (1, 2), (2, 3)], r);
    }

    [Fact]
    public void LeftJoin_KeepsUnmatchedLeftRows()
    {
        var r = Q.LeftJoin(Dados.Vendas, f => (int?)f.Id, v => v.FuncionarioId, (f, v) => (f.Id, Venda: v?.Id)).ToArray();
        Assert.Equal([(1, 1), (1, 2), (2, 3), (3, null), (4, null), (5, null)], r);
    }

    [Fact]
    public void RightJoin_KeepsUnmatchedRightRows()
    {
        var r = Q.RightJoin(Dados.Vendas, f => (int?)f.Id, v => v.FuncionarioId, (f, v) => (Func: f?.Id, v.Id)).ToArray();
        Assert.Equal([(1, 1), (1, 2), (2, 3), (null, 4), (null, 5)], r);
    }

    [Fact]
    public void FullJoin_KeepsBothSides()
    {
        var r = Q.FullJoin(Dados.Vendas, f => (int?)f.Id, v => v.FuncionarioId, (f, v) => (Func: f?.Id, Venda: v?.Id)).ToArray();
        Assert.Equal([(1, 1), (1, 2), (2, 3), (3, null), (4, null), (5, null), (null, 4), (null, 5)], r);
    }

    [Fact]
    public void CrossJoin_IsCartesianProduct()
        => Assert.Equal(25, Q.CrossJoin(Dados.Vendas, (f, v) => (f.Id, v.Id)).Count());

    [Fact]
    public void CrossJoin_EnumeratesRightSideOnce()
    {
        var enumerations = 0;
        System.Collections.Generic.IEnumerable<int> Right()
        {
            enumerations++;
            yield return 1;
            yield return 2;
        }

        Assert.Equal(10, Q.CrossJoin(Right(), (f, x) => (f.Id, x)).Count());
        Assert.Equal(1, enumerations);
    }

    [Fact]
    public void Join_CompositeKeyWithNull_NeverMatches()
    {
        var left = new[] { (A: 1, B: (string?)null), (A: 2, B: (string?)"x") }.AsQuery();
        var right = new[] { (A: 1, B: (string?)null), (A: 2, B: (string?)"x") };

        var inner = left.InnerJoin(right, l => (l.A, l.B), r => (r.A, r.B), (l, r) => l.A).ToArray();
        var anon = left.InnerJoin(right, l => new { l.A, l.B }, r => new { r.A, r.B }, (l, r) => l.A).ToArray();
        var leftJoin = left.LeftJoin(right, l => (l.A, l.B), r => (r.A, r.B), (l, r) => (l.A, Matched: r.B is not null)).ToArray();

        Assert.Equal([2], inner);
        Assert.Equal([2], anon);
        Assert.Equal([(1, false), (2, true)], leftJoin);
    }

    [Fact]
    public void Join_EvaluatesKeySelectorOncePerRow()
    {
        var calls = 0;
        _ = Q.LeftJoin(Dados.Vendas, f => (int?)f.Id, v => { calls++; return v.FuncionarioId; }, (f, v) => f.Id).ToArray();
        Assert.Equal(Dados.Vendas.Count, calls);
    }
}
