using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EvilBrains.EvilStock.Api;

/// <summary>
/// Refuses the number of an enum and leaves its name to the framework's binder.
/// </summary>
internal sealed class EnumNameBinder(IModelBinder inner) : IModelBinder
{
    public async Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;

        // No name of an enum starts with a digit or a sign.
        if (value?.TrimStart() is [var first, ..] && (char.IsAsciiDigit(first) || first is '-' or '+'))
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "The value is not a name of the enum.");

            return;
        }

        await inner.BindModelAsync(bindingContext);
    }
}
