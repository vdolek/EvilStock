using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EvilBrains.EvilStock.Api;

/// <summary>
/// Lets only the exact name of one value through to the framework's binder, which would also take a number and combine
/// the numbers of a list.
/// </summary>
internal sealed class EnumNameBinder(IModelBinder inner) : IModelBinder
{
    public async Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;

        // A missing or an empty value is the framework's to judge.
        if (!string.IsNullOrEmpty(value) && !Enum.GetNames(bindingContext.ModelMetadata.UnderlyingOrModelType).Contains(value, StringComparer.Ordinal))
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "The value is not a name of the enum.");

            return;
        }

        await inner.BindModelAsync(bindingContext);
    }
}
