using System.ComponentModel.DataAnnotations;

namespace Aspnetsda.Models;

/// <summary>
/// Категория дерева. В C# это enum, а не строка: компилятор не даст опечататься
/// и передать в фильтр несуществующее значение. В JSON enum выводится строкой
/// благодаря JsonStringEnumConverter, зарегистрированному в Program.cs.
/// </summary>
public enum TreeCategory
{
    [Display(Name = "Хвойное")]
    Conifer = 1,

    [Display(Name = "Лиственное")]
    Deciduous = 2
}

/// <summary>
/// Одно дерево из каталога. Это доменная модель и одновременно DTO для API:
/// объект неизменяемый (init), поэтому его безопасно кэшировать в singleton.
/// </summary>
public sealed class TreeProduct
{
    public int Id { get; init; }

    /// <summary>Часть URL и CSS-идентификатор, например "sosna-obyкновенная".</summary>
    public string Slug { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string LatinName { get; init; } = string.Empty;

    public TreeCategory Category { get; init; }

    /// <summary>Высота в метрах: 3.5 означает «3,5 м».</summary>
    public decimal Height { get; init; }

    public int Age { get; init; }

    /// <summary>Цена в рублях. decimal, а не double, чтобы не терять копейки.</summary>
    public decimal Price { get; init; }

    /// <summary>Сколько деревьев есть в наличии. 0 — Sold out.</summary>
    public int Stock { get; init; }

    public bool IsFeatured { get; init; }

    public string Image { get; init; } = string.Empty;

    public string ShortDescription { get; init; } = string.Empty;

    /// <summary>Развёрнутое описание для карточки/будущей страницы товара.</summary>
    public string Description { get; init; } = string.Empty;

    public string Light { get; init; } = string.Empty;

    public string Soil { get; init; } = string.Empty;

    public string CrownWidth { get; init; } = string.Empty;

    /// <summary>Русская подпись категории для Razor-представлений.</summary>
    public string CategoryLabel => Category == TreeCategory.Conifer ? "Хвойное" : "Лиственное";

    /// <summary>Английский код категории для фильтров API и data-атрибутов.</summary>
    public string CategoryCode => Category == TreeCategory.Conifer ? "conifer" : "deciduous";

    /// <summary>Текст наличия: «В наличии: 7» или «Последнее дерево».</summary>
    public string StockLabel => Stock switch
    {
        <= 0 => "Нет в наличии",
        1 => "Последнее дерево",
        <= 3 => $"Осталось {Stock}",
        _ => $"В наличии: {Stock}"
    };
}
