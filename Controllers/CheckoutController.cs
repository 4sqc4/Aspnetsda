using Aspnetsda.Models;
using Aspnetsda.Services;
using Aspnetsda.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Aspnetsda.Controllers;

/// <summary>
/// Оформление заказа и страница подтверждения.
/// </summary>
[Route("checkout")]
public sealed class CheckoutController : Controller
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;

    public CheckoutController(ICartService cart, IOrderService orders)
    {
        _cart = cart;
        _orders = orders;
    }

    [HttpGet("")]
    public IActionResult Index()
    {
        var cart = _cart.GetCart();

        if (cart.IsEmpty)
        {
            TempData["ToastMessage"] = "Сначала добавьте дерево в корзину.";
            TempData["ToastType"] = "error";
            return RedirectToAction(nameof(CartController.Index), "Cart");
        }

        var model = new CheckoutPageViewModel
        {
            Form = new CheckoutViewModel(),
            Cart = cart
        };

        return View(model);
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutPageViewModel page, CancellationToken cancellationToken)
    {
        // Корзину всегда перечитываем на сервере: данным из формы доверять нельзя.
        page.Cart = _cart.GetCart();

        if (page.Cart.IsEmpty)
        {
            ModelState.AddModelError(string.Empty, "Корзина пуста. Добавьте дерево и попробуйте снова.");
        }

        if (!ModelState.IsValid)
        {
            return View(page);
        }

        try
        {
            var order = await _orders.CreateAsync(page.Form, page.Cart, cancellationToken);

            // Заказ сохранён — очищаем корзину, чтобы нельзя было оформить его дважды.
            _cart.Clear();

            TempData["ToastMessage"] = $"Заказ {order.Number} принят. Мы свяжемся с вами.";
            TempData["ToastType"] = "success";

            return RedirectToAction(nameof(Success), new { number = order.Number });
        }
        catch (InvalidOperationException exception)
        {
            // Например, файл заказов повреждён. Показываем ошибку в форме,
            // а не стандартную страницу 500.
            ModelState.AddModelError(string.Empty, exception.Message);
            return View(page);
        }
    }

    [HttpGet("success/{number}")]
    public async Task<IActionResult> Success(string number, CancellationToken cancellationToken)
    {
        var order = await _orders.GetByNumberAsync(number, cancellationToken);

        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }
}
