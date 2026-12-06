using Aspnetsda.Models;

namespace Aspnetsda.Services;

/// <summary>
/// Контракт каталога. Контроллеры зависят от интерфейса, а не от конкретного
/// класса: каталог можно заменить на базу данных, не меняя контроллеры.
/// </summary>
public interface ITreeCatalogService
{
    IReadOnlyList<TreeProduct> GetAll(TreeCategory? category = null, string? search = null);

    TreeProduct? GetById(int id);

    IReadOnlyList<TreeProduct> GetFeatured(int take = 3);
}
