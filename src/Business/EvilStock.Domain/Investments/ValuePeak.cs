namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The highest value of a period, as it was and lowered by what has left since, to tell a selection that outflows
/// emptied from one whose prices fell.
/// </summary>
internal sealed class ValuePeak
{
    private const decimal EmptiedShare = 0.01m;

    private decimal highest;

    // Lowered by each net outflow in the share it took, without a floor.
    private decimal remaining;

    public void Start(decimal value)
    {
        this.highest = value;
        this.remaining = value;
    }

    public void Add(decimal value, decimal netOutflow)
    {
        if (netOutflow > 0 && value + netOutflow > 0)
            this.remaining *= Math.Max(value, 0) / (value + netOutflow);

        this.highest = Math.Max(this.highest, value);
        this.remaining = Math.Max(this.remaining, value);
    }

    /// <summary>
    /// Whether the value at the end is below one percent of the highest value because of outflows.
    /// </summary>
    public bool Emptied(decimal endValue)
    {
        return endValue < this.highest * EmptiedShare && endValue >= this.remaining * EmptiedShare;
    }
}
