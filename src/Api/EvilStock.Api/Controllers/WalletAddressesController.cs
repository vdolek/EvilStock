using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Wallets;
using EvilBrains.EvilStock.Business.Wallets;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/accounts/{accountId:guid}/wallet-addresses")]
public class WalletAddressesController : ControllerBase
{
    /// <summary>
    /// The public addresses of the Trezor account, by network, then by address.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<WalletAddressItem>>> ListWalletAddresses([FromServices] IWalletAddressService addresses, [FromRoute] Guid accountId, CancellationToken token)
    {
        return await addresses.ListWalletAddresses(accountId, token) switch
        {
            IReadOnlyList<WalletAddressItem> items => this.Ok(items),
            WalletAddressFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Adds an address of the network, stored in the network's canonical form; on Bitcoin the public key of a native
    /// SegWit account.
    /// </summary>
    [HttpPost("")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<WalletAddressItem>> CreateWalletAddress([FromServices] IWalletAddressService addresses, [FromRoute] Guid accountId, [FromBody] WalletAddressCreate request, CancellationToken token)
    {
        return await addresses.AddWalletAddress(accountId, request, token) switch
        {
            WalletAddressItem item => this.StatusCode(StatusCodes.Status201Created, item),
            WalletAddressFailure failure => this.Fail(failure),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// Deletes the address; its transactions stay.
    /// </summary>
    [HttpDelete("{addressId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult> DeleteWalletAddress([FromServices] IWalletAddressService addresses, [FromRoute] Guid accountId, [FromRoute] Guid addressId, CancellationToken token)
    {
        return await addresses.DeleteWalletAddress(accountId, addressId, token) is { } failure ? this.Fail(failure) : this.NoContent();
    }

    private ActionResult Fail(WalletAddressFailure failure)
    {
        var (status, title) = failure switch
        {
            WalletAddressFailure.AccountNotFound => (StatusCodes.Status404NotFound, "The account does not exist"),
            WalletAddressFailure.AddressNotFound => (StatusCodes.Status404NotFound, "The address does not exist"),
            WalletAddressFailure.DuplicateAddress => (StatusCodes.Status409Conflict, "The address of the network is entered already"),
            WalletAddressFailure.NotTrezorAccount or WalletAddressFailure.InvalidAddress => (StatusCodes.Status400BadRequest, null),
            _ => throw new UnreachableException(),
        };

        if (status != StatusCodes.Status400BadRequest)
            return this.Problem(statusCode: status, title: title);

        var (key, error) = failure switch
        {
            WalletAddressFailure.NotTrezorAccount => ("accountId", "The account is not a Trezor account."),
            WalletAddressFailure.InvalidAddress => (nameof(WalletAddressCreate.Address), "The text is no address of the network; Bitcoin takes the zpub or xpub of a native SegWit account."),
            WalletAddressFailure.AccountNotFound or WalletAddressFailure.AddressNotFound or WalletAddressFailure.DuplicateAddress => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };

        this.ModelState.AddModelError(key, error);

        return this.ValidationProblem(this.ModelState);
    }
}
