using EvilBrains.EvilStock.Api.Contract.Tags;

namespace EvilBrains.EvilStock.Business.Tags;

public readonly union TagResult(TagItem, TagFailure);
