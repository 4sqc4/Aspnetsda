using Aspnetsda.Models;
using Aspnetsda.Services;
using Aspnetsda.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Aspnetsda.Controllers;

/// <summary>
/// Страница каталога. Фильтрация работает и без JavaScript: параметры
/// category/search приходят в query string, а сервер возвращает готовый список.
/// </summary>
[Route("catalog")]
public sealed class CatalogController : Controller
{
    private readonly ITreeCatalogService _catalog;

    public CatalogController(ITreeCatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet("")]
    public IActionResult Index([FromQuery] string? category, [FromQuery] string? search)
    {
        // Неизвестная категория в URL не должна ломать страницу — показываем всё.
        TreeCatalogService.TryParseCategory(category, out var parsedCategory);

        var products = _catalog.GetAll(parsedCategory, search);
        var allProducts = _catalog.GetAll();

        var model = new CatalogViewModel
        {
            Products = products,
            Category = parsedCategory?.ToString().ToLowerInvariant(),
            Search = search,
            TotalCount = allProducts.Count,
            ConiferCount = allProducts.Count(product => product.Category == TreeCategory.Conifer),
            DeciduousCount = allProducts.Count(product => product.Category == TreeCategory.Deciduous)
        };

        return View(model);
    }
}
