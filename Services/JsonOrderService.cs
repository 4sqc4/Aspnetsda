using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Aspnetsda.Models;

namespace Aspnetsda.Services;

/// <summary>
/// Сохраняет заказы в JSON-файл. Это компромисс для учебного проекта:
/// база данных здесь избыточна, но заказы должны переживать перезапуск.
///
/// Запись защищена SemaphoreSlim: два одновременных запроса не могут
/// прочитать один и тот же список и потерять заказ друг друга.
/// </summary>
public sealed class JsonOrderService : IOrderService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;
    private readonly ILogger<JsonOrderService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonOrderService(
        IWebHostEnvironment environment,
        IConfiguration configuration,
        ILogger<JsonOrderService> logger)
    {
        _logger = logger;

        var configuredPath = configuration["Orders:FilePath"] ?? "Data/orders.json";
        _filePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath);

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    public async Task<Order> CreateAsync(
        CheckoutViewModel form,
        CartView cart,
        CancellationToken cancellationToken = default)
    {
        if (cart.IsEmpty)
        {
            throw new InvalidOperationException("Нельзя оформить пустую корзину.");
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var orders = await ReadAllAsync(cancellationToken);
            var number = GenerateNumber(orders);

            var order = new Order
            {
                Number = number,
                CreatedAtUtc = DateTime.UtcNow,
                Status = "Новый",
                CustomerName = form.CustomerName.Trim(),
                Phone = form.Phone.Trim(),
                Email = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim(),
                City = form.City.Trim(),
                Address = form.Address.Trim(),
                DeliveryMethod = form.DeliveryMethod,
                Comment = string.IsNullOrWhiteSpace(form.Comment) ? null : form.Comment.Trim(),
                Lines = cart.Lines.Select(line => new OrderLine
                {
                    TreeId = line.Product.Id,
                    Name = line.Product.Name,
                    LatinName = line.Product.LatinName,
                    UnitPrice = line.Product.Price,
                    Quantity = line.Quantity
                }).ToList()
            };

            // Итог считает сервер по ценам каталога, а не браузер.
            order.Total = order.Lines.Sum(line => line.LineTotal);

            orders.Add(order);
            await WriteAllAsync(orders, cancellationToken);

            _logger.LogInformation("Создан заказ {OrderNumber} на сумму {Total} ₽", order.Number, order.Total);
            return order;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<Order?> GetByNumberAsync(string number, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            return null;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var orders = await ReadAllAsync(cancellationToken);
            return orders.FirstOrDefault(order =>
                order.Number.Equals(number.Trim(), StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<Order>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return new List<Order>();
        }

        try
        {
            await using var stream = new FileStream(
                _filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);

            return await JsonSerializer.DeserializeAsync<List<Order>>(stream, JsonOptions, cancellationToken)
                   ?? new List<Order>();
        }
        catch (JsonException exception)
        {
            // Не перезаписываем повреждённый файл: иначе потеряем все заказы.
            _logger.LogError(exception, "Файл заказов повреждён: {FilePath}", _filePath);
            throw new InvalidOperationException(
                "Не удалось прочитать файл заказов. Проверьте Data/orders.json.", exception);
        }
    }

    private async Task WriteAllAsync(List<Order> orders, CancellationToken cancellationToken)
    {
        // Сначала пишем во временный файл, затем атомарно заменяем основной.
        // Если приложение упадёт посреди записи, старый orders.json останется целым.
        var temporaryPath = _filePath + ".tmp";

        await using (var stream = new FileStream(
                         temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
        {
            await JsonSerializer.SerializeAsync(stream, orders, JsonOptions, cancellationToken);
        }

        File.Move(temporaryPath, _filePath, overwrite: true);
    }

    private static string GenerateNumber(IReadOnlyCollection<Order> existingOrders)
    {
        // 3 случайных байта = 6 hex-символов. Номер не раскрывает количество
        // заказов и не позволяет перебором угадать соседний заказ.
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var suffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(3));
            var number = $"KR-{DateTime.UtcNow:yyMM}-{suffix}";

            if (existingOrders.All(order => !order.Number.Equals(number, StringComparison.OrdinalIgnoreCase)))
            {
                return number;
            }
        }

        throw new InvalidOperationException("Не удалось сгенерировать уникальный номер заказа.");
    }
}
