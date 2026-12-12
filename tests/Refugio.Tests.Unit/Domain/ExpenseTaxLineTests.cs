using Refugio.Domain.Entities;

namespace Refugio.Tests.Domain;

public class ExpenseTaxLineTests
{
    // ── ExpenseTaxLine.Create ─────────────────────────────────────────────

    // A tax line is a Value Object: equal when its three values are equal.
    [Fact]
    public void TaxLines_WithSameValues_AreEqual()
    {
        Assert.Equal(ExpenseTaxLine.Create(21m, 100m, 21m), ExpenseTaxLine.Create(21m, 100m, 21m));
        Assert.NotEqual(ExpenseTaxLine.Create(21m, 100m, 21m), ExpenseTaxLine.Create(10m, 100m, 10m));
    }

    [Fact]
    public void Create_ValidTriplet_Succeeds()
    {
        var line = ExpenseTaxLine.Create(21m, 100m, 21m);
        Assert.Equal(21m, line.IvaRate.Value);
        Assert.Equal(100m, line.TaxBase.Value);
        Assert.Equal(21m, line.IvaAmount.Value);
    }

    [Fact]
    public void Create_ZeroRate_WithZeroImporte_Succeeds()
    {
        var line = ExpenseTaxLine.Create(0m, 50m, 0m);
        Assert.Equal(0m, line.IvaAmount.Value);
    }

    [Fact]
    public void Create_WrongImporte_Throws()
    {
        Assert.Throws<ArgumentException>(() => ExpenseTaxLine.Create(21m, 100m, 22m));
    }

    // F16: the spec requires Base > 0, IVA >= 0 and IvaAmount >= 0.
    [Theory]
    [InlineData(21, 0, 0)]
    [InlineData(21, -100, -21)]
    public void Create_NonPositiveBase_Throws(decimal iva, decimal taxBase, decimal ivaAmount)
        => Assert.Throws<ArgumentException>(() => ExpenseTaxLine.Create(iva, taxBase, ivaAmount));

    [Fact]
    public void Create_NegativeIva_Throws()
        => Assert.Throws<ArgumentException>(() => ExpenseTaxLine.Create(-21m, 100m, -21m));

    [Fact]
    public void Create_IvaAboveHundred_Throws()
        => Assert.Throws<ArgumentException>(() => ExpenseTaxLine.Create(101m, 100m, 101m));

    // Half-up rounding (Spanish invoicing), the same rule as the SPA. Bankers rounding would
    // give 0.10 for 21% of 0.50; Create_WrongImporte_Throws then refuses that value.
    [Theory]
    [InlineData(21, 0.50, 0.11)]
    [InlineData(10, 0.35, 0.04)]
    [InlineData(10, 0.25, 0.03)]
    public void Create_HalfCent_RoundsHalfUp(decimal iva, decimal taxBase, decimal ivaAmount)
        => Assert.Equal(ivaAmount, ExpenseTaxLine.Create(iva, taxBase, ivaAmount).IvaAmount.Value);

    [Fact]
    public void Create_SmallRoundingCase_Succeeds()
    {
        // 10% of 190.91 = 19.091 → rounded to 19.09
        var line = ExpenseTaxLine.Create(10m, 190.91m, 19.09m);
        Assert.Equal(19.09m, line.IvaAmount.Value);
    }

    // ── Expense.SetTaxLines ───────────────────────────────────────────────

    [Fact]
    public void SetTaxLines_ZeroLines_Throws()
    {
        var expense = Expense.Record("X", 121m, ExpenseCategory.Other, [(21m, 100m, 21m)]);
        Assert.Throws<ArgumentException>(() => expense.SetTaxLines([]));
    }

    [Fact]
    public void SetTaxLines_SixLines_Throws()
    {
        var expense = Expense.Record("X", 121m, ExpenseCategory.Other, [(21m, 100m, 21m)]);
        var sixLines = Enumerable.Repeat((21m, 100m, 21m), 6);
        Assert.Throws<ArgumentException>(() => expense.SetTaxLines(sixLines));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void SetTaxLines_ValidCount_Succeeds(int count)
    {
        var lines = Enumerable.Repeat((21m, 100m, 21m), count);
        var expense = Expense.Record("X", 121m * count, ExpenseCategory.Other, lines);
        Assert.Equal(count, expense.TaxLines.Count);
    }

    // ── The amount is the sum of TaxBase + IvaAmount over the tax lines ────────

    [Fact]
    public void Record_AmountNotMatchingTheTaxLines_Throws()
        => Assert.Throws<ArgumentException>(() =>
            Expense.Record("X", 100m, ExpenseCategory.Other, [(21m, 100m, 21m)]));

    [Fact]
    public void Record_AmountIsTheSumOverAllTaxLines()
    {
        var expense = Expense.Record("X", 143m, ExpenseCategory.Other, [(21m, 100m, 21m), (10m, 20m, 2m)]);
        Assert.Equal(143m, expense.Amount);
    }

    [Fact]
    public void Update_AmountNotMatchingTheTaxLines_Throws()
    {
        var expense = Expense.Record("X", 121m, ExpenseCategory.Other, [(21m, 100m, 21m)]);
        Assert.Throws<ArgumentException>(() =>
            expense.Update("X", 121m, ExpenseCategory.Other, null, [(21m, 200m, 42m)]));
    }

    [Fact]
    public void SetTaxLines_ChangingTheTotal_Throws()
    {
        var expense = Expense.Record("X", 121m, ExpenseCategory.Other, [(21m, 100m, 21m)]);
        Assert.Throws<ArgumentException>(() => expense.SetTaxLines([(21m, 200m, 42m)]));
    }
}
