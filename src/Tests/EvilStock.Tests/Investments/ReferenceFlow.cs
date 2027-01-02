namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// An amount that entered a selection <c>Time</c> days after the start of a period, negative when it left.
/// </summary>
internal sealed record ReferenceFlow(int Time, decimal Amount);
