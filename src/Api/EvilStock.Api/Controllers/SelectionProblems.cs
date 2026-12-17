using System.Diagnostics;
using EvilBrains.EvilStock.Business.Investments;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

/// <summary>
/// The answer to a selection or a range an investment endpoint refuses.
/// </summary>
internal static class SelectionProblems
{
    public static ActionResult Problem(ControllerBase controller, InvestmentHistoryFailure failure)
    {
        var (field, error) = failure switch
        {
            InvestmentHistoryFailure.FromAfterTo => ("from", "The from day must not be after the to day."),
            InvestmentHistoryFailure.FromOutOfRange => ("from", "The range must lie between 2000-01-01 and today."),
            InvestmentHistoryFailure.ToOutOfRange => ("to", "The range must lie between 2000-01-01 and today."),
            InvestmentHistoryFailure.MixedSelection => ("portfolioIds", "Select portfolios or tags, not both."),
            _ => throw new UnreachableException(),
        };

        controller.ModelState.AddModelError(field, error);

        return controller.ValidationProblem(controller.ModelState);
    }
}
