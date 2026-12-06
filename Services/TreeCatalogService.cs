using Aspnetsda.Models;

namespace Aspnetsda.Services;

/// <summary>
/// Каталог в памяти. Данные заданы прямо в коде, потому что учебный проект
/// не требует админки и базы: важно показать архитектуру ASP.NET Core.
/// В реальном магазине этот класс заменили бы репозиторием с EF Core.
/// </summary>
public sealed class TreeCatalogService : ITreeCatalogService
{
    // Массив неизменяем после создания. IReadOnlyList защищает от случайного
    // удаления товара из другого места программы.
    private static readonly IReadOnlyList<TreeProduct> Products = new List<TreeProduct>
    {
        new()
        {
            Id = 1,
            Slug = "sosna",
            Name = "Сосна обыкновенная",
            LatinName = "Pinus sylvestris",
            Category = TreeCategory.Conifer,
            Height = 3.5m,
            Age = 8,
            Price = 18900m,
            Stock = 12,
            IsFeatured = true,
            Image = "/images/products/pine.jpg",
            ShortDescription = "Смолистый ствол, ажурная крона и хвоя, которая пахнет летом.",
            Description = "Сосна обыкновенная — самое выносливое хвойное дерево средней полосы. " +
                          "Переносит морозы до −40 °C, растёт на бедных песчаных почвах и живёт более 200 лет. " +
                          "Наш посадочный материал выращен в открытом грунте и адаптирован к местному климату.",
            Light = "Солнце",
            Soil = "Песчаная, дренированная",
            CrownWidth = "2–3 м"
        },
        new()
        {
            Id = 2,
            Slug = "bereza",
            Name = "Берёза повислая",
            LatinName = "Betula pendula",
            Category = TreeCategory.Deciduous,
            Height = 4.0m,
            Age = 9,
            Price = 24500m,
            Stock = 7,
            IsFeatured = true,
            Image = "/images/products/birch.jpg",
            ShortDescription = "Белый ствол, ажурная крона и золото листьев в сентябре.",
            Description = "Берёза повислая украшает участок круглый год: весной — сережки, " +
                          "летом — сквозистая тень, осенью — золотая листва. Хорошо смотрится группой из трёх деревьев " +
                          "и быстро восстанавливается после обрезки.",
            Light = "Солнце / полутень",
            Soil = "Влажная, плодородная",
            CrownWidth = "3–4 м"
        },
        new()
        {
            Id = 3,
            Slug = "el",
            Name = "Ель европейская",
            LatinName = "Picea abies",
            Category = TreeCategory.Conifer,
            Height = 2.5m,
            Age = 7,
            Price = 21500m,
            Stock = 9,
            IsFeatured = true,
            Image = "/images/products/spruce.jpg",
            ShortDescription = "Классическая ель с плотной кроной — для парадной части сада.",
            Description = "Ель европейская образует правильный конус и отлично держит форму без обрезки. " +
                          "Подходит для живой изгороди, солитера и новогодней композиции. Требует регулярного полива " +
                          "в первый год после посадки.",
            Light = "Солнце / полутень",
            Soil = "Суглинок, влажная",
            CrownWidth = "1,5–2 м"
        },
        new()
        {
            Id = 4,
            Slug = "dub",
            Name = "Дуб черешчатый",
            LatinName = "Quercus robur",
            Category = TreeCategory.Deciduous,
            Height = 4.5m,
            Age = 12,
            Price = 32000m,
            Stock = 4,
            IsFeatured = false,
            Image = "/images/products/oak.jpg",
            ShortDescription = "Дерево на века: мощная крона, резной лист, плотная древесина.",
            Description = "Дуб черешчатый растёт медленно, но становится главным деревом участка на десятилетия. " +
                          "Даёт глубокую тень, устойчив к ветру и городским условиям. Мы привозим его с закрытой " +
                          "корневой системой — приживаемость выше, чем у саженцев с открытым корнем.",
            Light = "Солнце",
            Soil = "Плодородная, глубокая",
            CrownWidth = "4–6 м"
        },
        new()
        {
            Id = 5,
            Slug = "listvennica",
            Name = "Лиственница сибирская",
            LatinName = "Larix sibirica",
            Category = TreeCategory.Conifer,
            Height = 4.0m,
            Age = 9,
            Price = 26900m,
            Stock = 6,
            IsFeatured = false,
            Image = "/images/products/larch.jpg",
            ShortDescription = "Хвойное дерево, которое осенью становится золотым.",
            Description = "Лиственница сбрасывает хвою на зиму и этим отличается от ели и сосны. " +
                          "Весной она нежно-зелёная, осенью — янтарная. Быстро растёт, любит свет и не боится мороза. " +
                          "Прекрасный выбор для участка, где хочется сезонных перемен.",
            Light = "Солнце",
            Soil = "Дренированная, суглинок",
            CrownWidth = "2–3 м"
        },
        new()
        {
            Id = 6,
            Slug = "pihta",
            Name = "Пихта сибирская",
            LatinName = "Abies sibirica",
            Category = TreeCategory.Conifer,
            Height = 2.5m,
            Age = 8,
            Price = 23500m,
            Stock = 5,
            IsFeatured = false,
            Image = "/images/products/fir.jpg",
            ShortDescription = "Тёмная хвоя, бархатная тень и хвойный аромат без смолы.",
            Description = "Пихта сибирская — теневыносливое дерево с мягкой хвоей и узкой кроной. " +
                          "Подходит для небольших участков и лесных уголков. Важно сажать в защищённом от ветра месте " +
                          "и мульчировать приствольный круг.",
            Light = "Полутень",
            Soil = "Влажная, слабокислая",
            CrownWidth = "1,5–2 м"
        }
    };

    public IReadOnlyList<TreeProduct> GetAll(TreeCategory? category = null, string? search = null)
    {
        IEnumerable<TreeProduct> query = Products;

        if (category is not null)
        {
            query = query.Where(product => product.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(product =>
                product.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                product.LatinName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                product.ShortDescription.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToList();
    }

    public TreeProduct? GetById(int id) => Products.FirstOrDefault(product => product.Id == id);

    public IReadOnlyList<TreeProduct> GetFeatured(int take = 3) =>
        Products.Where(product => product.IsFeatured).Take(take).ToList();

    /// <summary>
    /// Разбирает значение фильтра из query string или API. Возвращает false,
    /// если строка не пустая, но не является известной категорией.
    /// </summary>
    public static bool TryParseCategory(string? value, out TreeCategory? category)
    {
        category = null;

        if (string.IsNullOrWhiteSpace(value) ||
            value.Equals("all", StringComparison.OrdinalIgnoreCase) ||
            value.Equals("все", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "conifer":
            case "conifers":
            case "хвойные":
            case "хвойное":
                category = TreeCategory.Conifer;
                return true;

            case "deciduous":
            case "лиственные":
            case "лиственное":
                category = TreeCategory.Deciduous;
                return true;

            default:
                return false;
        }
    }
}
