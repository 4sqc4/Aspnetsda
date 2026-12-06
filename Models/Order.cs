using System.ComponentModel.DataAnnotations;

namespace Aspnetsda.Models;

/// <summary>
/// Снимок одной позиции заказа. В отличие от CartViewLine здесь хранится копия
/// названия и цены на момент покупки: если завтра цена в каталоге изменится,
/// старый заказ не должен «подешеветь» или «подорожать».
/// </summary>
public sealed class OrderLine
{
    public int TreeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string LatinName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}

/// <summary>
/// Заказ. Сохраняется в Data/orders.json. Поля клиента — персональные данные,
/// поэтому API отдаёт только безопасную выжимку OrderSummaryResponse.
/// </summary>
public sealed class Order
{
    public string Number { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Новый";
    public string CustomerName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string City { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public DeliveryMethod DeliveryMethod { get; set; }
    public string? Comment { get; set; }
    public List<OrderLine> Lines { get; set; } = new();
    public decimal Total { get; set; }
}
