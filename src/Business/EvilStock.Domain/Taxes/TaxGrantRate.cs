namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The rate kind of an allocation year, which converts the cost of the shares granted in it when they are sold in a
/// later year; <c>Chosen</c> unless the year has two kinds to choose from and the user chose neither.
/// </summary>
public sealed record TaxGrantRate(TaxRateKind Kind, bool Chosen);
