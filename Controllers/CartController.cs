using Aspnetsda.Models;
using Aspnetsda.Services;
using Aspnetsda.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Aspnetsda.Controllers;

/// <summary>
/// Корзина: страница и четыре HTML-формы. Формы работают без JavaScript,
/// а сайт дополнительно перехватывает кнопки «В корзину» и обновляет счётчик
/// через API — так интерфейс остаётся быстрым, но не ломается без JS.
/// </summary>
[Route("cart")]
public sealed class CartController : Controller
{
    private readonly ICartService _cart;
    private readonly ITreeCatalogService _catalog;

    public CartController(ICartService cart, ITreeCatalogService catalog)
    {
        _cart = cart;
        _catalog = catalog;
    }

    [HttpGet("")]
    public IActionResult Index()
    {
        var cart = _cart.GetCart();

        var model = new CartPageViewModel
        {
            Cart = cart,
            Recommendations = _catalog.GetAll()
                .Where(product => cart.Lines.All(line => line.Product.Id != product.Id))
                .Take(3)
                .ToList()
        };

        return View(model);
    }

    [HttpPost("add")]
    [ValidateAntiForgeryToken]
    public IActionResult Add(int treeId, int quantity = 1, string? returnUrl = null)
    {
        var result = _cart.Add(treeId, quantity);
        SetToast(result);

        // Открытый редирект — уязвимость, при которой сайт перенаправляет
        // пользователя на чужой домен. Url.IsLocalUrl разрешает только свои пути.
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(CatalogController.Index), "Catalog");
    }

    [HttpPost("update")]
    [ValidateAntiForgeryToken]
    public IActionResult Update(int treeId, int quantity)
    {
        SetToast(_cart.Update(treeId, quantity));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("remove")]
    [ValidateAntiForgeryToken]
    public IActionResult Remove(int treeId)
    {
        SetToast(_cart.Remove(treeId));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("clear")]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        _cart.Clear();
        TempData["ToastMessage"] = "Корзина очищена.";
        TempData["ToastType"] = "success";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// TempData живёт до следующего запроса и переживает Redirect.
    /// Именно поэтому сообщение об успехе видно уже на странице каталога.
    /// </summary>
    private void SetToast(CartOperationResult result)
    {
        TempData["ToastMessage"] = result.Message;
        TempData["ToastType"] = result.IsSuccess ? "success" : "error";
    }
}
