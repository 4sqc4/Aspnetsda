using Aspnetsda.Models;

namespace Aspnetsda.ViewModels;

/// <summary>Данные главной страницы.</summary>
public sealed class HomeViewModel
{
    public IReadOnlyList<TreeProduct> Featured { get; init; } = Array.Empty<TreeProduct>();
    public int TreeCount { get; init; }
    public int SpeciesCount { get; init; }
}

/// <summary>
/// Данные страницы каталога. Category и Search приходят из query string
/// (?category=conifer&amp;search=сосна) и повторно используются в форме фильтра.
/// </summary>
public sealed class CatalogViewModel
{
    public IReadOnlyList<TreeProduct> Products { get; init; } = Array.Empty<TreeProduct>();
    public string? Category { get; init; }
    public string? Search { get; init; }
    public int TotalCount { get; init; }
    public int ConiferCount { get; init; }
    public int DeciduousCount { get; init; }
}

/// <summary>Корзина + несколько деревьев для блока «Возможно, понадобится».</summary>
public sealed class CartPageViewModel
{
    public required CartView Cart { get; init; }
    public IReadOnlyList<TreeProduct> Recommendations { get; init; } = Array.Empty<TreeProduct>();
}

/// <summary>
/// Страница оформления заказа: форма и правая колонка с составом корзины.
/// Form — отдельное свойство, чтобы на одной странице жили и форма, и сводка.
/// </summary>
public sealed class CheckoutPageViewModel
{
    public CheckoutViewModel Form { get; set; } = new();
    public CartView Cart { get; set; } = new();
}
