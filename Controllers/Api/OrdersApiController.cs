using Aspnetsda.Models;
using Aspnetsda.Models.Api;
using Aspnetsda.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aspnetsda.Controllers.Api;

/// <summary>
/// JSON API заказов. Оформляет текущую сессионную корзину и возвращает
/// безопасную выжимку без персональных данных.
/// </summary>
[ApiController]
[Route("api/orders")]
[Produces("application/json")]
public sealed class OrdersApiController : ControllerBase
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;

    public OrdersApiController(ICartService cart, IOrderService orders)
    {
        _cart = cart;
        _orders = orders;
    }

    /// <summary>POST /api/orders — оформить текущую корзину.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ProducesResponseType(typeof(OrderSummaryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<OrderSummaryResponse>> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var cart = _cart.GetCart();

        if (cart.IsEmpty)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Корзина пуста",
                detail: "Добавьте хотя бы одно дерево перед оформлением заказа.");
        }

        // API-контракт превращаем во внутреннюю модель формы. Дальше работает
        // тот же сервис заказов, что и у HTML-страницы оформления.
        var form = new CheckoutViewModel
        {
            CustomerName = request.CustomerName,
            Phone = request.Phone,
            Email = request.Email,
            City = request.City,
            Address = request.Address,
            DeliveryMethod = request.DeliveryMethod,
            Comment = request.Comment,
            Agreement = request.AcceptTerms
        };

        var order = await _orders.CreateAsync(form, cart, cancellationToken);
        _cart.Clear();

        var response = OrderSummaryResponse.FromOrder(order);
        return Created($"/api/orders/{order.Number}", response);
    }

    /// <summary>GET /api/orders/KR-2612-AB12CD — краткая информация о заказе.</summary>
    [HttpGet("{number}")]
    [ProducesResponseType(typeof(OrderSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderSummaryResponse>> Get(string number, CancellationToken cancellationToken)
    {
        var order = await _orders.GetByNumberAsync(number, cancellationToken);

        return order is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Заказ не найден")
            : Ok(OrderSummaryResponse.FromOrder(order));
    }
}
