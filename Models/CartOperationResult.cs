namespace Aspnetsda.Models;

/// <summary>
/// Результат операции с корзиной. Вместо исключений возвращаем понятный
/// результат: контроллер покажет Message пользователю, а API — в ProblemDetails.
/// </summary>
public sealed class CartOperationResult
{
    public bool IsSuccess { get; private init; }
    public string Message { get; private init; } = string.Empty;
    public required CartView Cart { get; init; }

    public static CartOperationResult Ok(string message, CartView cart) => new()
    {
        IsSuccess = true,
        Message = message,
        Cart = cart
    };

    public static CartOperationResult Fail(string message, CartView cart) => new()
    {
        IsSuccess = false,
        Message = message,
        Cart = cart
    };
}
