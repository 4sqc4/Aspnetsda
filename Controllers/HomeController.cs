using Aspnetsda.Services;
using Aspnetsda.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Aspnetsda.Controllers;

/// <summary>
/// Контроллер главной страницы и страницы ошибки.
/// Наследование от Controller даёт доступ к View(), ViewData, TempData и т.д.
/// </summary>
public sealed class HomeController : Controller
{
    private readonly ITreeCatalogService _catalog;

    public HomeController(ITreeCatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var all = _catalog.GetAll();

        var model = new HomeViewModel
        {
            Featured = _catalog.GetFeatured(3),
            TreeCount = all.Count,
            SpeciesCount = all.Select(product => product.LatinName).Distinct().Count()
        };

        return View(model);
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Error()
    {
        return View();
    }
}
