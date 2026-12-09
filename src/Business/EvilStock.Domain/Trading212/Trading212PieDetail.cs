namespace EvilBrains.EvilStock.Domain.Trading212;

public sealed record Trading212PieDetail(IReadOnlyList<Trading212PieInstrument> Instruments, Trading212PieSettings Settings);
