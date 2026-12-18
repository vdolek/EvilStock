using EvilBrains.EvilStock.Api.Contract.Projections;

namespace EvilBrains.EvilStock.Business.Projections;

public readonly union ProjectionResult(ProjectionItem, ProjectionFailure);
