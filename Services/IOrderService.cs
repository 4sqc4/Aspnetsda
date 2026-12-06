using Aspnetsda.Models;

namespace Aspnetsda.Services;

/// <summary>Контракт сервиса заказов.</summary>
public interface IOrderService
{
    Task<Order> CreateAsync(CheckoutViewModel form, CartView cart, CancellationToken cancellationToken = default);

    Task<Order?> GetByNumberAsync(string number, CancellationToken cancellationToken = default);
}
