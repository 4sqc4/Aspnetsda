using System.ComponentModel.DataAnnotations;
using Aspnetsda.Models;
using Aspnetsda.Validation;

namespace Aspnetsda.Models.Api;

/// <summary>Ответ GET /api/trees: количество и сами деревья.</summary>
public sealed record TreeListResponse(int Count, IReadOnlyList<TreeProduct> Items);

/// <summary>Тело POST /api/cart/items.</summary>
public sealed class AddCartItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Некорректный идентификатор дерева")]
    public int TreeId { get; set; }

    [Range(1, 10, ErrorMessage = "За один раз можно добавить от 1 до 10 деревьев")]
    public int Quantity { get; set; } = 1;
}

/// <summary>Тело PATCH /api/cart/items/{treeId}.</summary>
public sealed class UpdateCartItemRequest
{
    [Range(1, 10, ErrorMessage = "Количество должно быть от 1 до 10")]
    public int Quantity { get; set; }
}

/// <summary>
/// Тело POST /api/orders. Это отдельный контракт API, а не MVC-модель формы:
/// так изменение HTML-формы не сломает внешних клиентов API.
/// </summary>
public sealed class CreateOrderRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string CustomerName { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\+?[0-9\s\-()]{10,20}$")]
    public string Phone { get; set; } = string.Empty;

    [EmailAddress, StringLength(120)]
    public string? Email { get; set; }

    [Required, StringLength(80)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(220, MinimumLength = 5)]
    public string Address { get; set; } = string.Empty;

    public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.Pickup;

    [StringLength(600)]
    public string? Comment { get; set; }

    [MustBeTrue(ErrorMessage = "Нужно подтвердить согласие на обработку данных")]
    public bool AcceptTerms { get; set; }
}

/// <summary>Безопасная выжимка заказа: без адреса, телефона и email.</summary>
public sealed record OrderSummaryResponse(
    string Number,
    DateTime CreatedAtUtc,
    string Status,
    decimal Total,
    string DeliveryMethodLabel,
    int ItemCount,
    IReadOnlyList<OrderLineSummary> Items)
{
    public static OrderSummaryResponse FromOrder(Order order) => new(
        order.Number,
        order.CreatedAtUtc,
        order.Status,
        order.Total,
        order.DeliveryMethod switch
        {
            DeliveryMethod.Pickup => "Самовывоз из питомника",
            DeliveryMethod.CityDelivery => "Доставка по городу",
            DeliveryMethod.Intercity => "Межгородская перевозка",
            _ => "Не указан"
        },
        order.Lines.Sum(line => line.Quantity),
        order.Lines
            .Select(line => new OrderLineSummary(line.Name, line.LatinName, line.UnitPrice, line.Quantity, line.LineTotal))
            .ToList());
}

public sealed record OrderLineSummary(
    string Name,
    string LatinName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);
