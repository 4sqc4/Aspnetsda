using Aspnetsda.Models;
using Aspnetsda.Models.Api;
using Aspnetsda.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aspnetsda.Controllers.Api;

/// <summary>
/// Публичный JSON API каталога. Эти методы не возвращают HTML и не зависят
/// от Razor: их может вызвать мобильное приложение или curl.
/// </summary>
[ApiController]
[Route("api/trees")]
[Produces("application/json")]
public sealed class TreesApiController : ControllerBase
{
    private readonly ITreeCatalogService _catalog;

    public TreesApiController(ITreeCatalogService catalog)
    {
        _catalog = catalog;
    }

    /// <summary>GET /api/trees?category=conifer&amp;search=сосна</summary>
    [HttpGet]
    [ProducesResponseType(typeof(TreeListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<TreeListResponse> GetAll(
        [FromQuery] string? category,
        [FromQuery] string? search)
    {
        if (!TreeCatalogService.TryParseCategory(category, out var parsedCategory))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Неизвестная категория",
                detail: "Используйте category=conifer, category=deciduous или не передавайте параметр.");
        }

        var products = _catalog.GetAll(parsedCategory, search);
        return Ok(new TreeListResponse(products.Count, products));
    }

    /// <summary>GET /api/trees/3</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(TreeProduct), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<TreeProduct> GetById(int id)
    {
        var product = _catalog.GetById(id);

        return product is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Дерево не найдено")
            : Ok(product);
    }
}
