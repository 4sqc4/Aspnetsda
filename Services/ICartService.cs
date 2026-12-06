using Aspnetsda.Models;

namespace Aspnetsda.Services;

/// <summary>
/// Контракт корзины. Все методы работают с текущей сессией пользователя.
/// </summary>
public interface ICartService
{
    CartView GetCart();

    CartOperationResult Add(int treeId, int quantity = 1);

    CartOperationResult Update(int treeId, int quantity);

    CartOperationResult Remove(int treeId);

    void Clear();
}
