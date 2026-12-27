using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace EvilBrains.EvilStock.Api;

/// <summary>
/// Binds an enum of a route or a query by its name only.
/// </summary>
internal sealed class EnumNameBinderProvider(MvcOptions options) : IModelBinderProvider
{
    private readonly EnumTypeModelBinderProvider inner = new(options);

    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        return this.inner.GetBinder(context) is { } binder ? new EnumNameBinder(binder) : null;
    }
}
