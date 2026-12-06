namespace Aspnetsda.Models;

/// <summary>
/// Строка корзины, «собранная» из CartLine + актуальных данных каталога.
/// Именно этот объект получает представление: в нём уже есть цена и сумма.
/// </summary>
public sealed class CartViewLine
{
    public required TreeProduct Product { get; init; }
    public required int Quantity { get; init; }
    public decimal LineTotal => Product.Price * Quantity;
}

/// <summary>
/// Готовая к показу корзина: строки, количество единиц и итоговая сумма.
/// </summary>
public sealed class CartView
{
    public IReadOnlyList<CartViewLine> Lines { get; init; } = Array.Empty<CartViewLine>();

    /// <summary>Сумма всех количеств (2 сосны + 1 берёза = 3).</summary>
    public int ItemCount => Lines.Sum(line => line.Quantity);

    public int UniqueCount => Lines.Count;

    public decimal Subtotal => Lines.Sum(line => line.LineTotal);

    public bool IsEmpty => Lines.Count == 0;
}
