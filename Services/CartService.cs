using System.Text.Json;
using Aspnetsda.Models;

namespace Aspnetsda.Services;

/// <summary>
/// Корзина на основе сессии. В cookie хранится только идентификатор сессии,
/// а сам JSON корзины — на сервере (в данном случае в памяти).
///
/// Почему не хранить корзину в localStorage? Тогда её не увидит сервер,
/// нельзя безопасно проверить остатки и цену, а оформление заказа станет
/// полностью зависимым от JavaScript.
/// </summary>
public sealed class CartService : ICartService
{
    private const string SessionKey = "krona.cart.v1";
    private const int MaxQuantityPerLine = 10;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ITreeCatalogService _catalog;
    private readonly ILogger<CartService> _logger;

    public CartService(
        IHttpContextAccessor httpContextAccessor,
        ITreeCatalogService catalog,
        ILogger<CartService> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _catalog = catalog;
        _logger = logger;
    }

    // HttpContext может быть null только вне HTTP-запроса (например, в фоновой
    // задаче). В контроллерах он всегда есть, поэтому здесь допустим null-forgiving.
    private ISession Session =>
        _httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("Сессия доступна только внутри HTTP-запроса.");

    public CartView GetCart()
    {
        var cart = ReadCart();

        // Превращаем «сырые» строки из сессии в строки с актуальной ценой.
        // Если товар исчез из каталога, строка просто не показывается.
        var lines = cart.Lines
            .Select(line => new { Line = line, Product = _catalog.GetById(line.TreeId) })
            .Where(pair => pair.Product is not null)
            .Select(pair => new CartViewLine
            {
                Product = pair.Product!,
                Quantity = pair.Product!.Stock > 0
                    ? Math.Clamp(pair.Line.Quantity, 1, pair.Product.Stock)
                    : 0
            })
            .Where(line => line.Quantity > 0)
            .ToList();

        return new CartView { Lines = lines };
    }

    public CartOperationResult Add(int treeId, int quantity = 1)
    {
        var cartView = GetCart();
        var product = _catalog.GetById(treeId);

        if (product is null)
        {
            return CartOperationResult.Fail("Такого дерева нет в каталоге.", cartView);
        }

        if (product.Stock <= 0)
        {
            return CartOperationResult.Fail("Это дерево уже забронировано. Выберите другое.", cartView);
        }

        if (quantity < 1 || quantity > MaxQuantityPerLine)
        {
            return CartOperationResult.Fail("За один раз можно добавить от 1 до 10 деревьев.", cartView);
        }

        var cart = ReadCart();
        var line = cart.Lines.FirstOrDefault(item => item.TreeId == treeId);
        var currentQuantity = line?.Quantity ?? 0;
        var newQuantity = currentQuantity + quantity;

        if (newQuantity > product.Stock)
        {
            return CartOperationResult.Fail(
                $"В наличии только {product.Stock} шт. этого дерева.", cartView);
        }

        if (newQuantity > MaxQuantityPerLine)
        {
            return CartOperationResult.Fail(
                $"В одной корзине может быть не больше {MaxQuantityPerLine} деревьев одного вида.", cartView);
        }

        if (line is null)
        {
            cart.Lines.Add(new CartLine { TreeId = treeId, Quantity = quantity });
        }
        else
        {
            line.Quantity = newQuantity;
        }

        SaveCart(cart);
        return CartOperationResult.Ok($"{product.Name} — в корзине.", GetCart());
    }

    public CartOperationResult Update(int treeId, int quantity)
    {
        var cartView = GetCart();
        var product = _catalog.GetById(treeId);

        if (product is null)
        {
            return CartOperationResult.Fail("Такого дерева нет в каталоге.", cartView);
        }

        if (quantity < 1 || quantity > MaxQuantityPerLine)
        {
            return CartOperationResult.Fail("Количество должно быть от 1 до 10.", cartView);
        }

        if (quantity > product.Stock)
        {
            return CartOperationResult.Fail(
                $"В наличии только {product.Stock} шт. этого дерева.", cartView);
        }

        var cart = ReadCart();
        var line = cart.Lines.FirstOrDefault(item => item.TreeId == treeId);

        if (line is null)
        {
            return CartOperationResult.Fail("Этого дерева нет в корзине.", cartView);
        }

        line.Quantity = quantity;
        SaveCart(cart);
        return CartOperationResult.Ok("Количество обновлено.", GetCart());
    }

    public CartOperationResult Remove(int treeId)
    {
        var cart = ReadCart();
        var removed = cart.Lines.RemoveAll(item => item.TreeId == treeId);

        if (removed == 0)
        {
            return CartOperationResult.Fail("Этого дерева нет в корзине.", GetCart());
        }

        SaveCart(cart);
        return CartOperationResult.Ok("Дерево убрано из корзины.", GetCart());
    }

    public void Clear()
    {
        Session.Remove(SessionKey);
    }

    private Cart ReadCart()
    {
        var json = Session.GetString(SessionKey);

        if (string.IsNullOrWhiteSpace(json))
        {
            return new Cart();
        }

        try
        {
            var cart = JsonSerializer.Deserialize<Cart>(json, JsonOptions);
            return cart ?? new Cart();
        }
        catch (JsonException exception)
        {
            // Повреждённую корзину не показываем пользователю: начинаем заново.
            _logger.LogWarning(exception, "Не удалось прочитать корзину из сессии. Создана новая корзина.");
            Session.Remove(SessionKey);
            return new Cart();
        }
    }

    private void SaveCart(Cart cart)
    {
        cart.UpdatedAtUtc = DateTime.UtcNow;
        var json = JsonSerializer.Serialize(cart, JsonOptions);
        Session.SetString(SessionKey, json);
    }
}
