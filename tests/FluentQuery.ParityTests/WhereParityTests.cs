using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace FluentQuery.ParityTests;

/// <summary>
/// Cada caso é um <c>WHERE</c> escrito em SQL e o equivalente no FluentQuery; os Ids devolvidos têm de ser iguais.
/// O foco é <c>NULL</c>: comparações, <c>NOT</c>, <c>IN</c>, <c>BETWEEN</c> e precedência.
/// </summary>
public sealed class WhereParityTests(SqliteFixture fixture) : IClassFixture<SqliteFixture>
{
    private static readonly Dictionary<string, Func<Query<Row>, Query<Row>>> Cases = new(StringComparer.Ordinal)
    {
        ["A = 1"] = q => q.Where(r => r.A).EqualTo(1),
        ["A <> 1"] = q => q.Where(r => r.A).NotEqualTo(1),
        ["NOT (A = 1)"] = q => q.AndNotGroup(g => g.Where(r => r.A).EqualTo(1)),
        ["A > 1"] = q => q.Where(r => r.A).GreaterThan(1),
        ["A >= 2"] = q => q.Where(r => r.A).GreaterThanOrEqualTo(2),
        ["A < 2"] = q => q.Where(r => r.A).LessThan(2),
        ["A <= 1"] = q => q.Where(r => r.A).LessThanOrEqualTo(1),
        ["NOT (A > 1)"] = q => q.AndNotGroup(g => g.Where(r => r.A).GreaterThan(1)),
        ["A = NULL"] = q => q.Where(r => r.A).EqualTo(null),
        ["A <> NULL"] = q => q.Where(r => r.A).NotEqualTo(null),
        ["NOT (A = NULL)"] = q => q.AndNotGroup(g => g.Where(r => r.A).EqualTo(null)),
        ["A = NULL OR Id = 1"] = q => q.Where(r => r.A).EqualTo(null).Or(r => r.Id).EqualTo(1),
        ["A IS NULL"] = q => q.Where(r => r.A).IsNull(),
        ["A IS NOT NULL"] = q => q.Where(r => r.A).IsNotNull(),
        ["NOT (A IS NULL)"] = q => q.AndNotGroup(g => g.Where(r => r.A).IsNull()),
        ["A IN (1, 2)"] = q => q.Where(r => r.A).In(1, 2),
        ["A NOT IN (1, 2)"] = q => q.Where(r => r.A).Not().In(1, 2),
        ["A IN (1, NULL)"] = q => q.Where(r => r.A).In(1, null),
        ["A NOT IN (1, NULL)"] = q => q.Where(r => r.A).Not().In(1, null),
        ["NOT (A IN (1, NULL))"] = q => q.AndNotGroup(g => g.Where(r => r.A).In(1, null)),
        ["Id = 1 OR A NOT IN (1, NULL)"] = q => q.Where(r => r.Id).EqualTo(1).Or(r => r.A).Not().In(1, null),
        ["A BETWEEN 1 AND 2"] = q => q.Where(r => r.A).Between(1, 2),
        ["A NOT BETWEEN 1 AND 2"] = q => q.Where(r => r.A).Not().Between(1, 2),
        ["A BETWEEN 2 AND 1"] = q => q.Where(r => r.A).Between(2, 1),
        ["A BETWEEN NULL AND 2"] = q => q.Where(r => r.A).Between(null, 2),
        ["A NOT BETWEEN NULL AND 1"] = q => q.Where(r => r.A).Not().Between(null, 1),
        ["A NOT BETWEEN 2 AND NULL"] = q => q.Where(r => r.A).Not().Between(2, null),
        ["NOT (A BETWEEN NULL AND 1)"] = q => q.AndNotGroup(g => g.Where(r => r.A).Between(null, 1)),
        ["A = B"] = q => q.Where(r => r.A).EqualToColumn(r => r.B),
        ["A <> B"] = q => q.Where(r => r.A).NotEqualToColumn(r => r.B),
        ["NOT (A = B)"] = q => q.AndNotGroup(g => g.Where(r => r.A).EqualToColumn(r => r.B)),
        ["A > B"] = q => q.Where(r => r.A).GreaterThanColumn(r => r.B),
        ["A < B"] = q => q.Where(r => r.A).LessThanColumn(r => r.B),
        ["A = 1 OR B = 2 AND S = 'y'"] = q => q.Where(r => r.A).EqualTo(1).Or(r => r.B).EqualTo(2).And(r => r.S).EqualTo("y"),
        ["A = 1 AND B = 1 OR A IS NULL AND S = 'x'"] = q => q.Where(r => r.A).EqualTo(1).And(r => r.B).EqualTo(1).Or(r => r.A).IsNull().And(r => r.S).EqualTo("x"),
        ["A = 2 OR A = 3 AND B = 2 OR S = ''"] = q => q.Where(r => r.A).EqualTo(2).Or(r => r.A).EqualTo(3).And(r => r.B).EqualTo(2).Or(r => r.S).EqualTo(string.Empty),
        ["(A = 1 OR A = 2) AND B = 2"] = q => q.AndGroup(g => g.Where(r => r.A).EqualTo(1).Or(r => r.A).EqualTo(2)).And(r => r.B).EqualTo(2),
        ["NOT (A > 1 OR B > 1)"] = q => q.AndNotGroup(g => g.Where(r => r.A).GreaterThan(1).Or(r => r.B).GreaterThan(1)),
        ["NOT (A > 1 AND B IS NOT NULL)"] = q => q.AndNotGroup(g => g.Where(r => r.A).GreaterThan(1).And(r => r.B).IsNotNull()),
        ["NOT (A > 1) OR NOT (B > 1)"] = q => q.AndNotGroup(g => g.Where(r => r.A).GreaterThan(1)).OrNotGroup(g => g.Where(r => r.B).GreaterThan(1)),
        ["S = 'x'"] = q => q.Where(r => r.S).EqualTo("x"),
        ["S <> 'x'"] = q => q.Where(r => r.S).NotEqualTo("x"),
        ["S LIKE 'x%'"] = q => q.Where(r => r.S).Like("x%"),
        ["S NOT LIKE 'x%'"] = q => q.Where(r => r.S).Not().Like("x%"),
        ["NOT (S LIKE '_')"] = q => q.AndNotGroup(g => g.Where(r => r.S).Like("_")),
        ["S > 'x'"] = q => q.Where(r => r.S).GreaterThan("x"),
    };

    public static TheoryData<string> Where => [.. Cases.Keys];

    [Theory]
    [MemberData(nameof(Where))]
    public void Where_MatchesSqlite(string where)
    {
        var expected = fixture.Database.Ids($"SELECT Id FROM t WHERE {where} ORDER BY Id;");
        var actual = Cases[where](SqliteDatabase.Query).OrderBy(r => r.Id).Select(r => r.Id).ToArray();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void EveryCaseFiltersSomethingOrIsDeliberatelyEmpty()
    {
        // Proteção contra casos triviais: a bateria tem de ter resultados vazios e não vazios.
        var sizes = Cases.Keys.Select(w => fixture.Database.Ids($"SELECT Id FROM t WHERE {w};").Length).ToList();
        Assert.Contains(0, sizes);
        Assert.Contains(sizes, n => n > 0 && n < SqliteDatabase.Rows.Count);
    }
}
