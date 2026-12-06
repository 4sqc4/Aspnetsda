using Aspnetsda.Models;
using Aspnetsda.Models.Api;
using Aspnetsda.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aspnetsda.Controllers.Api;

/// <summary>
/// JSON API корзины. Все изменения требуют anti-forgery-токен, потому что
/// запросы меняют состояние и используют cookie сессии (защита от CSRF).
/// </summary>
[ApiController]
[Route("api/cart")]
[Produces("application/json")]
public sealed class CartApiController : ControllerBase
{
    private readonly ICartService _cart;

    public CartApiController(ICartService cart)
    {
        _cart = cart;
    }

    /// <summary>GET /api/cart — текущая корзина и итоговая сумма.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(CartView), StatusCodes.Status200OK)]
    public ActionResult<CartView> Get() => Ok(_cart.GetCart());

    /// <summary>POST /api/cart/items — добавить дерево.</summary>
    [HttpPost("items")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(CartView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<CartView> Add([FromBody] AddCartItemRequest request)
    {
        var result = _cart.Add(request.TreeId, request.Quantity);

        return result.IsSuccess
            ? Ok(result.Cart)
            : Problem(statusCode: StatusCodes.Status400BadRequest, title: "Не удалось добавить дерево", detail: result.Message);
    }

    /// <summary>PATCH /api/cart/items/3 — изменить количество.</summary>
    [HttpPatch("items/{treeId:int}")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(CartView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<CartView> Update(int treeId, [FromBody] UpdateCartItemRequest request)
    {
        var result = _cart.Update(treeId, request.Quantity);

        return result.IsSuccess
            ? Ok(result.Cart)
            : Problem(statusCode: StatusCodes.Status400BadRequest, title: "Не удалось изменить количество", detail: result.Message);
    }

    /// <summary>DELETE /api/cart/items/3 — убрать дерево.</summary>
    [HttpDelete("items/{treeId:int}")]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(CartView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<CartView> Remove(int treeId)
    {
        var result = _cart.Remove(treeId);

        return result.IsSuccess
            ? Ok(result.Cart)
            : Problem(statusCode: StatusCodes.Status400BadRequest, title: "Не удалось убрать дерево", detail: result.Message);
    }

    /// <summary>DELETE /api/cart — очистить корзину.</summary>
    [HttpDelete]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Clear()
    {
        _cart.Clear();
        return NoContent();
    }
}
