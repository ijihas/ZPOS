// Weighted average cost rules (spec 5.12): purchases average in, sales leave at the average, negative stock takes
// the next purchase's cost.
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using Position = PosSaas.Modules.InventoryAccounts.Inventory.Domain.StockMath.Position;

namespace PosSaas.UnitTests;

public class StockMathTests
{
    [Fact]
    public void Weighted_average_after_several_purchases()
    {
        var p = new Position(0, 0);
        p = StockMath.In(p, 10, 100m); // 10 @ 100
        p = StockMath.In(p, 20, 130m); // + 20 @ 130 → (1000 + 2600) / 30 = 120
        Assert.Equal((30m, 120m), (p.Quantity, p.AverageCost));
        p = StockMath.In(p, 5, 50m); // + 5 @ 50 → (3600 + 250) / 35 = 110
        Assert.Equal((35m, 110m), (p.Quantity, p.AverageCost));
        Assert.Equal(3850m, p.Value);
    }

    [Fact]
    public void Sale_leaves_at_the_current_average_which_does_not_change()
    {
        var p = StockMath.In(StockMath.In(new Position(0, 0), 10, 100m), 10, 120m); // avg 110
        var (after, cost) = StockMath.Out(p, 4);
        Assert.Equal(110m, cost);
        Assert.Equal((16m, 110m), (after.Quantity, after.AverageCost));
        Assert.Equal(1760m, after.Value);
    }

    [Fact]
    public void Average_keeps_four_decimals()
    {
        var p = StockMath.In(StockMath.In(new Position(0, 0), 3, 1m), 4, 2m); // 11 / 7 = 1.571428…
        Assert.Equal(1.5714m, p.AverageCost);
    }

    [Fact]
    public void Stock_can_go_negative_and_the_next_purchase_sets_the_cost()
    {
        var p = StockMath.In(new Position(0, 0), 2, 10m);
        var (negative, _) = StockMath.Out(p, 5);
        Assert.Equal(-3m, negative.Quantity);
        Assert.Equal(10m, negative.AverageCost);

        var refilled = StockMath.In(negative, 10, 12m);
        Assert.Equal((7m, 12m), (refilled.Quantity, refilled.AverageCost));
    }

    [Fact]
    public void Free_goods_lower_the_cost_per_unit()
    {
        // 10 bought for 100 + 2 free: 100 / 12 per unit.
        var p = StockMath.In(new Position(0, 0), 12, StockMath.RoundCost(100m / 12));
        Assert.Equal(8.3333m, p.AverageCost);
    }

    [Fact]
    public void Quantities_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StockMath.In(new Position(0, 0), 0, 1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => StockMath.Out(new Position(5, 1), -1));
    }
}
