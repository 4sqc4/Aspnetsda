namespace Aspnetsda.Models;

/// <summary>
/// Одна строка корзины в сессии. Храним только id дерева и количество:
/// цену и название нельзя хранить в cookie/сессии как источник истины,
/// иначе пользователь сможет подменить цену. Все цены берутся из каталога.
/// </summary>
public sealed class CartLine
{
    public int TreeId { get; set; }
    public int Quantity { get; set; }
}

/// <summary>
/// Корзина — объект, который сериализуется в JSON и кладётся в сессию.
/// </summary>
public sealed class Cart
{
    public List<CartLine> Lines { get; set; } = new();

    /// <summary>Время последнего изменения. Показывается в служебных целях.</summary>
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
