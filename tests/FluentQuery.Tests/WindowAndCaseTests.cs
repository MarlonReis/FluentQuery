using System.Linq;
using Xunit;

namespace FluentQuery.Tests;

public class WindowAndCaseTests
{
    private static Query<Funcionario> Q => Dados.Funcionarios.AsQuery();

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859", Justification = "O tipo IEnumerable força a sobrecarga de Assert.Equal que aceita elementos nulos.")]
    private static System.Collections.Generic.IEnumerable<string?> Seq(params string?[] values) => values;

    [Fact]
    public void RowNumber_Rank_DenseRank_KeepOriginalOrder()
    {
        Assert.Equal([5, 2, 3, 4, 1], Q.WithRowNumber(f => f.Idade).Select(x => x.RowNumber).ToArray());
        Assert.Equal([5, 2, 3, 3, 1], Q.WithRank(f => f.Idade).Select(x => x.Rank).ToArray());
        Assert.Equal([4, 2, 3, 3, 1], Q.WithDenseRank(f => f.Idade).Select(x => x.DenseRank).ToArray());
    }

    [Fact]
    public void Window_PartitionBy_And_Descending()
    {
        var r = Q.WithRowNumber(f => f.Idade, partitionBy: f => f.Departamento?.Id, descending: true)
            .Select(x => (x.Item.Id, x.RowNumber)).ToArray();
        Assert.Equal([(1, 1), (2, 1), (3, 1), (4, 1), (5, 2)], r);
    }

    [Fact]
    public void LagLead()
    {
        var lag = Q.WithLag(f => f.Id, f => f.Nome).Select(x => x.Value).AsEnumerable();
        var lead = Q.WithLead(f => f.Id, f => f.Nome, offset: 2).Select(x => x.Value).AsEnumerable();
        Assert.Equal<string?>(Seq(null, "Ana", "Bruno", "Carla", null), lag);
        Assert.Equal<string?>(Seq("Carla", null, "Diego", null, null), lead);
    }

    [Fact]
    public void RunningTotal()
        => Assert.Equal([40, 65, 96, 127, 146], Q.WithRunningTotal(f => f.Id, f => f.Idade).Select(x => x.Total).ToArray());

    [Fact]
    public void Case_WhenElse_And_End()
    {
        var faixa = Case.Of<Funcionario, string>()
            .When(f => f.Salario >= 10000m, "Alta")
            .WhenQuery(q => q.Where(f => f.Salario).Between(5000m, 9999.99m), "Média")
            .Else("Baixa");

        Assert.Equal(["Alta", "Média", "Baixa", "Média", "Média"], Q.Select(faixa).ToArray());

        var semElse = Case.Of<Funcionario, string>().When(f => f.Idade > 35, "Sênior").End();
        Assert.Equal<string?>(Seq("Sênior", null, null, null, null), Q.Select(semElse));
    }
}
