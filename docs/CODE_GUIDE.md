# КРОНА — подробный разбор кода

**Проект:** учебный веб-сервис питомника взрослых деревьев  
**Стек:** C#, ASP.NET Core 8 MVC, Razor, HTML/CSS/JavaScript, JSON  
**Репозиторий:** <https://github.com/4sqc4/Aspnetsda>  
**Дата документа:** декабрь 2026

---

## Как читать этот документ

Это не краткий обзор, а рабочая инструкция к проекту. Документ устроен так, чтобы его можно было читать как с начала, так и точечно — по названию файла.

Для C#-кода разобрана каждая строка или каждая логическая группа строк: что она делает, зачем нужна и что сломается, если её убрать. Для Razor-разметки, CSS и JavaScript разобраны каждый блок, каждая функция и каждый значимый селектор.

Соглашения:

- **Жирным** выделены термины, которые впервые встречаются.
- В блоках `csharp`, `cshtml`, `css`, `js` — реальные фрагменты проекта (могут быть сокращены только длинные строки данных).
- «Сервис» — класс с логикой, не привязанной к HTTP.
- «Контроллер» — класс, который принимает HTTP-запрос и выбирает ответ.
- «Модель» — класс с данными.
- «Представление» / «view» — Razor-файл `.cshtml`.

Полный список файлов и структуру папок см. в [README](../README.md#как-устроен-проект).

---

## 1. Общая картина

### 1.1. Что делает приложение

КРОНА — небольшой интернет-магазин деревьев. Пользователь:

1. открывает главную страницу и знакомится с питомником;
2. переходит в каталог, фильтрует хвойные/лиственные, ищет по названию;
3. добавляет деревья в корзину;
4. меняет количество или удаляет позиции;
5. заполняет форму оформления;
6. получает страницу подтверждения с номером заказа.

Параллельно приложение предоставляет JSON API для тех же сущностей. HTML-страницы и API используют **одни и те же сервисы**, поэтому логика не дублируется.

### 1.2. Почему MVC, а не Minimal API

В проекте есть и страницы, и API. MVC удобнее для страниц:

- **M**odel — данные (`TreeProduct`, `Order`, `CartView`);
- **V**iew — Razor-разметка;
- **C**ontroller — обработка запроса.

API-контроллеры наследуются от `ControllerBase` и возвращают JSON, а не View. Это позволяет держать HTML и JSON в одном приложении, но с разными контрактами.

### 1.3. Слои

```text
HTTP
 │
 ├─ Middleware (Program.cs)
 │    ├─ обработка исключений
 │    ├─ статические файлы
 │    ├─ маршрутизация
 │    ├─ сессия
 │    └─ авторизация
 │
 ├─ Controllers
 │    ├─ HomeController       → Views/Home/Index.cshtml
 │    ├─ CatalogController    → Views/Catalog/Index.cshtml
 │    ├─ CartController       → Views/Cart/Index.cshtml
 │    ├─ CheckoutController   → Views/Checkout/Index.cshtml, Success.cshtml
 │    └─ Api/*                → JSON
 │
 ├─ Services
 │    ├─ ITreeCatalogService / TreeCatalogService
 │    ├─ ICartService / CartService
 │    └─ IOrderService / JsonOrderService
 │
 └─ Storage
      ├─ ISession (корзина, в памяти процесса)
      └─ Data/orders.json (заказы)
```

**Контроллер не знает, как хранится корзина.** Он вызывает `ICartService.Add(...)`. Если завтра корзину перенесут в Redis, контроллер не изменится. Это и есть смысл интерфейсов и DI.

### 1.4. Путь запроса `GET /catalog`

1. Kestrel принимает HTTP-запрос.
2. `UseStaticFiles` проверяет, не запрошен ли файл из `wwwroot`. Для `/catalog` файла нет — идём дальше.
3. `UseRouting` сопоставляет URL с атрибутом `[Route("catalog")]` на `CatalogController`.
4. `UseSession` подготавливает сессию (нужна layout-у для счётчика корзины).
5. MVC создаёт `CatalogController`, внедряет `ITreeCatalogService`.
6. Model binding читает `category` и `search` из query string.
7. `CatalogController.Index` вызывает `_catalog.GetAll(...)`.
8. Возвращается `View(model)`; Razor выполняет `Views/Catalog/Index.cshtml`.
9. Готовый HTML уходит в ответ.

### 1.5. Путь запроса `POST /api/cart/items`

1. Маршрутизация находит `CartApiController.Add`.
2. `[ApiController]` автоматически проверяет `ModelState`; ошибки DTO → `400`.
3. `[ValidateAntiForgeryToken]` проверяет заголовок `RequestVerificationToken` и cookie.
4. JSON тела десериализуется в `AddCartItemRequest`.
5. `CartApiController` вызывает `ICartService.Add`.
6. `CartService` читает корзину из сессии, проверяет остаток, сохраняет.
7. Контроллер возвращает `Ok(cartView)` → JSON.
8. Браузер обновляет счётчик и показывает toast.

### 1.6. Путь оформления заказа

1. `GET /checkout` проверяет, что корзина не пуста. Пустая → redirect в `/cart`.
2. Пользователь заполняет `CheckoutViewModel`.
3. `POST /checkout` заново читает корзину **с сервера**.
4. `ModelState.IsValid` проверяет DataAnnotations.
5. `JsonOrderService.CreateAsync` под семафором читает `orders.json`, создаёт снимок позиций, считает итог, пишет файл атомарно.
6. `CartService.Clear()` очищает сессию.
7. Redirect на `/checkout/success/{number}`.
8. Страница успеха читает заказ из файла и показывает его.

---

## 2. Файлы проекта и их роли

| Файл | Роль |
|---|---|
| `Aspnetsda.csproj` | настройки сборки, target framework, nullable |
| `Program.cs` | точка входа: DI, middleware, маршруты |
| `appsettings.json` | конфигурация, путь к файлу заказов |
| `Properties/launchSettings.json` | профиль запуска на порту 5080 |
| `run.cmd`, `scripts/run.ps1` | запуск на Windows с поиском SDK |
| `Models/TreeProduct.cs` | дерево каталога, enum категории |
| `Models/Cart.cs` | «сырая» корзина для сессии |
| `Models/CartView.cs` | корзина, обогащённая данными каталога |
| `Models/CartOperationResult.cs` | результат операции с сообщением |
| `Models/CheckoutViewModel.cs` | поля формы + правила валидации |
| `Models/Order.cs` | заказ и снимок позиций |
| `Models/Api/ApiContracts.cs` | DTO API, ответы, маппинг |
| `Validation/MustBeTrueAttribute.cs` | кастомная валидация чекбокса |
| `ViewModels/PageViewModels.cs` | модели страниц |
| `Services/ITreeCatalogService.cs` | контракт каталога |
| `Services/TreeCatalogService.cs` | каталог в памяти |
| `Services/ICartService.cs` | контракт корзины |
| `Services/CartService.cs` | корзина в сессии |
| `Services/IOrderService.cs` | контракт заказов |
| `Services/JsonOrderService.cs` | заказы в JSON-файле |
| `Controllers/*.cs` | HTML-страницы |
| `Controllers/Api/*.cs` | JSON API |
| `Views/Shared/_Layout.cshtml` | общий каркас страниц |
| `Views/Shared/_TreeCard.cshtml` | переиспользуемая карточка дерева |
| `Views/Home/Index.cshtml` | главная |
| `Views/Catalog/Index.cshtml` | каталог |
| `Views/Cart/Index.cshtml` | корзина |
| `Views/Checkout/Index.cshtml` | форма заказа |
| `Views/Checkout/Success.cshtml` | подтверждение |
| `wwwroot/css/site.css` | вся визуальная система |
| `wwwroot/js/site.js` | прогрессивные улучшения |
| `scripts/smoke-test.ps1` | сквозной тест API |

---

## 3. `Aspnetsda.csproj` — построчно

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <RootNamespace>Aspnetsda</RootNamespace>
    <AssemblyName>Aspnetsda</AssemblyName>
    <InvariantGlobalization>false</InvariantGlobalization>
  </PropertyGroup>
</Project>
```

- `<Project Sdk="Microsoft.NET.Sdk.Web">` — выбирает веб-SDK. Он подключает ASP.NET Core, Kestrel, генерацию Razor, статические файлы и нужные ссылки на сборки.
- `<TargetFramework>net8.0</TargetFramework>` — приложение собирается под .NET 8 (LTS). Другие версии SDK не подойдут без смены target framework.
- `<Nullable>enable</Nullable>` — включает nullable-контекст. Компилятор предупреждает, если строке может быть присвоен `null`, а код этого не ожидает. В проекте это видно по `string?`, `TreeProduct?`, `CartOperationResult?`.
- `<ImplicitUsings>enable</ImplicitUsings>` — автоматически подключает `System`, `System.Linq`, `System.Collections.Generic`, `Microsoft.AspNetCore.Builder`, `Microsoft.AspNetCore.Http` и другие частые namespace. Именно поэтому в файлах нет длинного списка `using`.
- `<RootNamespace>Aspnetsda</RootNamespace>` — корневой namespace. Все классы лежат в `Aspnetsda.*`.
- `<AssemblyName>Aspnetsda</AssemblyName>` — имя итоговой сборки `Aspnetsda.dll`.
- `<InvariantGlobalization>false</InvariantGlobalization>` — разрешает полноценную культуру `ru-RU`. Если поставить `true`, приложение не сможет использовать русские форматы дат и чисел, а `CultureInfo("ru-RU")` в `Program.cs` упадёт.

NuGet-пакетов нет: проект использует только встроенные возможности ASP.NET Core. Это упрощает запуск и убирает зависимость от интернета.

---

## 4. `Program.cs` — построчно

`Program.cs` использует **top-level statements**: компилятор сам создаёт класс `Program` и метод `Main`, а строки файла становятся телом `Main`. Порядок важен: сначала создаётся `builder`, затем регистрируются сервисы, затем вызывается `Build()`, затем настраивается конвейер.

### 4.1. Using-директивы

```csharp
using System.Globalization;
using System.Text.Json.Serialization;
using Aspnetsda.Services;
using Microsoft.AspNetCore.Http;
```

- `System.Globalization` — нужен для `CultureInfo`.
- `System.Text.Json.Serialization` — для `JsonStringEnumConverter`.
- `Aspnetsda.Services` — интерфейсы и реализации каталога, корзины, заказов.
- `Microsoft.AspNetCore.Http` — `SameSiteMode`, `ISession`, `IHttpContextAccessor`.
- `Microsoft.AspNetCore.Mvc` не подключён: в `Program.cs` не используются типы MVC напрямую, а `AddControllersWithViews()` доступен через implicit usings.

### 4.2. Создание builder

```csharp
var builder = WebApplication.CreateBuilder(args);
```

`WebApplication.CreateBuilder`:

1. читает `appsettings.json` и `appsettings.{Environment}.json`;
2. читает переменные окружения и аргументы командной строки;
3. настраивает логирование;
4. создаёт DI-контейнер;
5. подготавливает Kestrel.

`args` — аргументы командной строки, например `--urls http://localhost:5080`.

### 4.3. Культура

```csharp
var ruRu = new CultureInfo("ru-RU");
CultureInfo.DefaultThreadCurrentCulture = ruRu;
CultureInfo.DefaultThreadCurrentUICulture = ruRu;
```

- `new CultureInfo("ru-RU")` — объект русской культуры.
- `DefaultThreadCurrentCulture` — формат чисел, дат и валюты для новых потоков. Благодаря этому `decimal.ToString("N0")` даёт `18 900`, а не `18900`.
- `DefaultThreadCurrentUICulture` — язык ресурсов и сообщений. В нашем случае сообщения заданы строками, но настройка всё равно корректна.

Важно: JSON-сериализация `System.Text.Json` не зависит от культуры и всегда использует инвариантный формат. Поэтому API отдаёт `18900`, а Razor — `18 900`.

### 4.4. MVC и JSON

```csharp
builder.Services
    .AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
```

- `AddControllersWithViews()` регистрирует MVC: контроллеры, Razor, model binding, валидацию, фильтры, JSON-форматтеры.
- `AddJsonOptions` настраивает системный `System.Text.Json`.
- `JsonStringEnumConverter` превращает enum в строку. Без него `TreeCategory.Conifer` в JSON был бы `1`, а с ним — `"Conifer"`. Строки удобнее для клиентов и устойчивее к изменению порядка значений.

### 4.5. Доступ к HttpContext

```csharp
builder.Services.AddHttpContextAccessor();
```

Регистрирует `IHttpContextAccessor`. `CartService` живёт в scoped-контейнере и не имеет прямого доступа к `HttpContext` (он не контроллер), поэтому получает его через этот интерфейс. Это позволяет читать `HttpContext.Session`.

### 4.6. Сессия

```csharp
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".krona.session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromDays(7);
});
```

- `AddDistributedMemoryCache()` — хранилище сессий в памяти. В продакшене заменяется на Redis/SQL.
- `Cookie.Name` — имя cookie; префикс `.krona.` отличает её от других приложений на localhost.
- `HttpOnly = true` — JavaScript не может прочитать cookie. Это снижает риск кражи сессии через XSS.
- `IsEssential = true` — cookie не блокируется баннерами согласия, потому что без неё корзина не работает.
- `SameSite = Lax` — cookie отправляется при переходах по ссылкам, но не при сторонних POST. Дополнительная защита от CSRF.
- `IdleTimeout = 7 days` — сессия живёт 7 дней без активности.

Важно: **сессия хранит только идентификатор в cookie**, а данные — на сервере. Cookie не содержит JSON корзины.

### 4.7. Регистрация сервисов

```csharp
builder.Services.AddSingleton<ITreeCatalogService, TreeCatalogService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddSingleton<IOrderService, JsonOrderService>();
```

- `AddSingleton` — один экземпляр на всё приложение. Каталог неизменяем, его можно держать в памяти. `JsonOrderService` тоже singleton, потому что его `SemaphoreSlim` должен быть общим для всех запросов.
- `AddScoped` — один экземпляр на HTTP-запрос. Корзина привязана к сессии текущего запроса; создавать её singleton нельзя.
- Интерфейс в первом аргументе, реализация во втором. Контроллеры запрашивают интерфейс, а не класс.

### 4.8. Build

```csharp
var app = builder.Build();
```

С этого момента DI-контейнер построен, конфигурация прочитана, можно настраивать middleware. До `Build()` менять сервисы уже нельзя.

### 4.9. Обработка ошибок

```csharp
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
```

- `IsDevelopment()` — проверяет переменную `ASPNETCORE_ENVIRONMENT`. При `dotnet run` обычно `Development`.
- `UseDeveloperExceptionPage()` показывает стектрейс и детали исключения. Это удобно локально и недопустимо в продакшене.
- `UseExceptionHandler("/Home/Error")` перенаправляет ошибку на аккуратную страницу.
- `UseHsts()` добавляет заголовок `Strict-Transport-Security` для HTTPS. В локальном HTTP он не мешает.

### 4.10. Статические файлы, маршрутизация, сессия

```csharp
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();
```

Порядок обязателен:

1. `UseStaticFiles` — если запрошен `/css/site.css`, отдаёт файл и не идёт дальше.
2. `UseRouting` — вычисляет, какой endpoint соответствует URL.
3. `UseSession` — подключает сессию до контроллеров. Если поставить после `MapControllers`, сессия будет недоступна.
4. `UseAuthorization` — проверка прав. Сейчас политик нет, но middleware оставлен для будущего.

### 4.11. Маршруты

```csharp
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
```

- `MapControllers()` включает атрибутные маршруты `[Route("api/trees")]`, `[Route("catalog")]` и т.д.
- `MapControllerRoute` — классический маршрут `/Home/Index`, `/Home/Error`. Если контроллер/действие не указаны, подставляются `Home` и `Index`, поэтому `/` открывает главную.
- `{id?}` — необязательный сегмент. В текущем проекте почти не используется, но оставлен как стандарт MVC.

### 4.12. Запуск

```csharp
app.Run();
```

Запускает Kestrel и блокирует поток до остановки. Адрес берётся из `launchSettings.json` (`http://localhost:5080`) или аргумента `--urls`.

---

## 5. Конфигурация

### 5.1. `appsettings.json`

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Orders": {
    "FilePath": "Data/orders.json"
  }
}
```

- `Logging.LogLevel.Default` — общий уровень логов.
- `Microsoft.AspNetCore: Warning` — не засорять консоль информационными сообщениями фреймворка.
- `AllowedHosts` — какие Host-заголовки принимать. `*` допустим для учебного локального проекта.
- `Orders:FilePath` — относительный путь к файлу заказов. `JsonOrderService` соединяет его с `ContentRootPath`, поэтому файл оказывается в `H:\Aspnetsda\Data\orders.json`.

### 5.2. `launchSettings.json`

```json
"http": {
  "commandName": "Project",
  "launchBrowser": false,
  "applicationUrl": "http://localhost:5080",
  "environmentVariables": {
    "ASPNETCORE_ENVIRONMENT": "Development"
  }
}
```

- `commandName: Project` — запуск через `dotnet run`, а не IIS Express.
- `applicationUrl` — фиксированный порт 5080.
- `launchBrowser: false` — браузер открывает пользователь, а не dotnet.
- `ASPNETCORE_ENVIRONMENT` — включает Development-режим и подробные ошибки.

### 5.3. `run.cmd`

Скрипт сначала проверяет пользовательскую установку `%USERPROFILE%\.dotnet\sdk`. Это важно: в системном `PATH` может оказаться только runtime из `C:\Program Files\dotnet`, который не умеет собирать проекты. Если пользовательский SDK найден, скрипт выставляет `DOTNET_ROOT`, добавляет папку в `PATH` и запускает `dotnet run`. Если её нет — ищет `dotnet` в `PATH`. В конце вызывается `dotnet run --launch-profile http`.

---

## 6. Модели

### 6.1. `Models/TreeProduct.cs`

#### Enum `TreeCategory`

```csharp
public enum TreeCategory
{
    [Display(Name = "Хвойное")]
    Conifer = 1,
    [Display(Name = "Лиственное")]
    Deciduous = 2
}
```

- `enum` — набор именованных констант. В коде нельзя случайно написать `"conifer"` с опечаткой: компилятор потребует `TreeCategory.Conifer`.
- `= 1` и `= 2` — явные числовые значения. Они фиксируют контракт: если кто-то вставит новое значение между ними, старые числа не сдвинутся.
- `[Display(Name = ...)]` — атрибут для UI. Сейчас русские подписи формируются в `CategoryLabel`, но атрибут полезен для будущих форм и Swagger.

#### Класс `TreeProduct`

Каждое свойство:

| Строка | Назначение |
|---|---|
| `Id` | первичный ключ в памяти; используется в URL API и корзине |
| `Slug` | человекочитаемый идентификатор для будущих SEO-ссылок |
| `Name` | русское название |
| `LatinName` | латинское название для карточки |
| `Category` | `TreeCategory` |
| `Height` | высота в метрах, `decimal` |
| `Age` | возраст в годах |
| `Price` | цена в рублях, `decimal` |
| `Stock` | остаток |
| `IsFeatured` | показывать на главной |
| `Image` | путь к изображению в `wwwroot` |
| `ShortDescription` | одна строка для карточки |
| `Description` | полное описание |
| `Light` | требование к свету |
| `Soil` | требование к почве |
| `CrownWidth` | ширина кроны |
| `CategoryLabel` | вычисляемая русская подпись |
| `CategoryCode` | `conifer`/`deciduous` для фильтров |
| `StockLabel` | текст наличия |

Почему `init`, а не `set`:

```csharp
public string Name { get; init; } = string.Empty;
```

`init` разрешает присвоить значение только при создании объекта (в object initializer). После создания товар нельзя случайно изменить. Это важно для singleton-каталога: один запрос не должен переписать цену для всех.

`StockLabel` использует `switch` expression:

```csharp
public string StockLabel => Stock switch
{
    <= 0 => "Нет в наличии",
    1 => "Последнее дерево",
    <= 3 => $"Осталось {Stock}",
    _ => $"В наличии: {Stock}"
};
```

- `=>` — свойство только для чтения, вычисляется при каждом обращении.
- `switch` с реляционными паттернами (`<= 3`) читается лучше цепочки `if`.
- `_` — «все остальные случаи».

### 6.2. `Models/Cart.cs`

```csharp
public sealed class CartLine
{
    public int TreeId { get; set; }
    public int Quantity { get; set; }
}
```

`CartLine` — минимальная информация, которая хранится в сессии. Здесь **нет цены и названия** специально: это защита от подмены. Сервер всегда смотрит цену в каталоге.

```csharp
public sealed class Cart
{
    public List<CartLine> Lines { get; set; } = new();
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
```

- `List<CartLine>` инициализируется пустым списком, чтобы `Lines.Add(...)` не падал с `NullReferenceException`.
- `UpdatedAtUtc` — момент последнего изменения. Показывать его пользователю не обязательно, но он полезен для отладки и будущей синхронизации.

### 6.3. `Models/CartView.cs`

`CartViewLine` — не то, что хранится, а то, что показывается:

```csharp
public sealed class CartViewLine
{
    public required TreeProduct Product { get; init; }
    public required int Quantity { get; init; }
    public decimal LineTotal => Product.Price * Quantity;
}
```

- `required` — компилятор требует заполнить свойство при создании. Это защищает от «полупустой» строки.
- `LineTotal` считается автоматически.
- `Product` — актуальные данные каталога, а не копия из сессии.

`CartView`:

```csharp
public IReadOnlyList<CartViewLine> Lines { get; init; } = Array.Empty<CartViewLine>();
public int ItemCount => Lines.Sum(line => line.Quantity);
public int UniqueCount => Lines.Count;
public decimal Subtotal => Lines.Sum(line => line.LineTotal);
public bool IsEmpty => Lines.Count == 0;
```

- `IReadOnlyList` не даёт представлению случайно удалить строку.
- `ItemCount` — сумма количеств (2 сосны + 1 берёза = 3).
- `UniqueCount` — число разных деревьев.
- `Subtotal` — деньги. `decimal`, не `double`.
- `IsEmpty` — удобный флаг для Razor.

### 6.4. `Models/CartOperationResult.cs`

```csharp
public sealed class CartOperationResult
{
    public bool IsSuccess { get; private init; }
    public string Message { get; private init; } = string.Empty;
    public required CartView Cart { get; init; }

    public static CartOperationResult Ok(string message, CartView cart) => new() { ... };
    public static CartOperationResult Fail(string message, CartView cart) => new() { ... };
}
```

Зачем отдельный класс результата:

- сервис не бросает исключение на ожидаемую бизнес-ошибку («нет в наличии»);
- контроллер получает и флаг, и готовое сообщение, и актуальную корзину;
- HTML-форма и API используют один и тот же результат.

`private init` позволяет задать `IsSuccess` только внутри класса через фабрики `Ok`/`Fail`. Снаружи изменить результат нельзя.

### 6.5. `Models/CheckoutViewModel.cs`

Это модель формы. Каждый атрибут — правило, которое проверяет ASP.NET Core до вызова действия контроллера.

| Поле | Атрибуты | Что проверяют |
|---|---|---|
| `CustomerName` | `[Required]`, `[StringLength(80, MinimumLength = 2)]` | имя обязательно, 2–80 символов |
| `Phone` | `[Required]`, `[RegularExpression]` | телефон обязателен, допустимые символы |
| `Email` | `[EmailAddress]`, `[StringLength(120)]` | необязателен, но если задан — валидный |
| `City` | `[Required]`, `[StringLength(80)]` | город обязателен |
| `Address` | `[Required]`, `[StringLength(220, MinimumLength = 5)]` | адрес 5–220 символов |
| `DeliveryMethod` | — | enum, по умолчанию `Pickup` |
| `Comment` | `[StringLength(600)]` | необязательный, но не длиннее 600 |
| `Agreement` | `[MustBeTrue]` | чекбокс обязателен |

`RegularExpression` для телефона:

```csharp
[RegularExpression(@"^\+?[0-9\s\-()]{10,20}$", ErrorMessage = "...")]
```

- `^` и `$` — вся строка целиком;
- `\+?` — необязательный плюс;
- `[0-9\s\-()]` — цифры, пробелы, дефис, скобки;
- `{10,20}` — длина 10–20 символов.

Это не строгая проверка телефонных номеров мира, а защита от мусора. Для реального проекта лучше использовать библиотеку `libphonenumber`.

`DeliveryMethodLabel` — switch expression, который превращает enum в русскую подпись для страницы успеха и писем.

### 6.6. `Validation/MustBeTrueAttribute.cs`

```csharp
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class MustBeTrueAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is bool boolean && boolean)
            return ValidationResult.Success;

        return new ValidationResult(
            ErrorMessage ?? "Значение должно быть подтверждено.",
            new[] { validationContext.MemberName ?? string.Empty });
    }
}
```

- `AttributeUsage` говорит, куда можно вешать атрибут: на свойство, поле или параметр.
- `ValidationAttribute` — базовый класс DataAnnotations.
- `IsValid` вызывается при проверке модели.
- `value is bool boolean && boolean` — одновременно проверяет тип и значение.
- `ValidationResult.Success` — ошибки нет.
- `MemberName` — имя поля, чтобы ошибка попала в правильный `<span asp-validation-for>`.

Без этого атрибута пришлось бы вручную проверять `Model.Agreement` в контроллере и добавлять ошибку в `ModelState`. Атрибут переиспользуем.

### 6.7. `Models/Order.cs`

`OrderLine` — снимок:

```csharp
public sealed class OrderLine
{
    public int TreeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string LatinName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}
```

Почему здесь хранятся `Name` и `UnitPrice`, хотя в корзине они не хранятся:

- заказ — исторический документ;
- если завтра цена вырастет, старый заказ должен остаться с прежней ценой;
- если товар исчезнет из каталога, заказ всё равно должен отображаться.

`Order` содержит номер, дату, статус, контактные данные, способ получения, комментарий, строки и итог. `CreatedAtUtc` хранится в UTC, а на странице показывается в локальном времени.

### 6.8. `Models/Api/ApiContracts.cs`

Здесь несколько DTO:

- `TreeListResponse(int Count, IReadOnlyList<TreeProduct> Items)` — ответ каталога.
- `AddCartItemRequest` — тело POST корзины, с `[Range]`.
- `UpdateCartItemRequest` — тело PATCH.
- `CreateOrderRequest` — отдельный контракт API, не связанный с MVC-формой.
- `OrderSummaryResponse` — безопасная выжимка заказа.
- `OrderLineSummary` — строка выжимки.

`record` выбран для ответов, потому что это неизменяемые данные с готовым `ToString`, равенством и лаконичным синтаксисом. Для входных DTO используются классы: model binding и атрибуты валидации работают с ними привычнее.

`CreateOrderRequest` повторяет поля формы, но **не** использует `CheckoutViewModel` напрямую. Причина: HTML-форма и публичный API — разные контракты. Изменение подписи кнопки в форме не должно ломать мобильный клиент.

`OrderSummaryResponse.FromOrder` — статический маппинг:

```csharp
public static OrderSummaryResponse FromOrder(Order order) => new(
    order.Number,
    order.CreatedAtUtc,
    order.Status,
    order.Total,
    order.DeliveryMethod switch { ... },
    order.Lines.Sum(line => line.Quantity),
    order.Lines.Select(line => new OrderLineSummary(...)).ToList());
```

Он намеренно не включает `CustomerName`, `Phone`, `Email`, `Address`. API по номеру заказа не должен отдавать персональные данные.

### 6.9. `ViewModels/PageViewModels.cs`

- `HomeViewModel` — избранные деревья и счётчики.
- `CatalogViewModel` — товары, выбранная категория, поиск, количества по категориям.
- `CartPageViewModel` — корзина + рекомендации.
- `CheckoutPageViewModel` — `Form` и `Cart` рядом.

`CheckoutPageViewModel` нужен, чтобы на одной странице жили и форма, и сводка заказа. В Razor поля называются `Form.CustomerName`, поэтому модель связывается с вложенным объектом.

---

## 7. Сервисы

### 7.1. Зачем интерфейсы

`ITreeCatalogService`, `ICartService`, `IOrderService` описывают **что** умеет сервис, не **как**. Контроллеры зависят от интерфейсов. Это даёт:

- возможность подменить реализацию в тестах;
- единую точку регистрации в DI;
- явный контракт для чтения кода.

### 7.2. `TreeCatalogService`

Каталог — `static readonly IReadOnlyList<TreeProduct> Products`. Статический список создаётся один раз при старте приложения. `IReadOnlyList` запрещает `Add`/`Remove` снаружи, но сами объекты `TreeProduct` неизменяемы благодаря `init`.

Каждый товар задан object initializer:

```csharp
new()
{
    Id = 1,
    Slug = "sosna",
    Name = "Сосна обыкновенная",
    ...
}
```

`GetAll`:

```csharp
IEnumerable<TreeProduct> query = Products;

if (category is not null)
    query = query.Where(product => product.Category == category);

if (!string.IsNullOrWhiteSpace(search))
{
    var term = search.Trim();
    query = query.Where(product =>
        product.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        product.LatinName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        product.ShortDescription.Contains(term, StringComparison.OrdinalIgnoreCase));
}

return query.ToList();
```

- `IEnumerable` позволяет строить цепочку лениво.
- Фильтр по категории применяется только если категория передана.
- `IsNullOrWhiteSpace` отсекает `null`, `""` и строки из пробелов.
- `Trim` убирает пробелы по краям.
- `Contains(..., OrdinalIgnoreCase)` ищет без учёта регистра. `Ordinal` быстрее культурного сравнения и подходит для коротких названий.
- `ToList()` материализует результат, чтобы дальше нельзя было изменить исходный список.

`GetById` — `FirstOrDefault`; если id нет, возвращает `null`.

`GetFeatured` — фильтр по `IsFeatured` и `Take(take)`. `Take` безопасен, если товаров меньше запрошенного.

`TryParseCategory`:

```csharp
public static bool TryParseCategory(string? value, out TreeCategory? category)
```

- `out` — метод возвращает два значения: успех и распарсенную категорию.
- Пустая строка, `all`, `все` → `category = null`, `return true`.
- `conifer/conifers/хвойные/хвойное` → `Conifer`.
- `deciduous/лиственные/лиственное` → `Deciduous`.
- Неизвестное значение → `false`; контроллер API вернёт 400, а страница каталога просто покажет всё.

### 7.3. `CartService`

#### Константы и JSON

```csharp
private const string SessionKey = "krona.cart.v1";
private const int MaxQuantityPerLine = 10;
private static readonly JsonSerializerOptions JsonOptions = new()
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};
```

- `SessionKey` — ключ, под которым JSON лежит в сессии. Версия `v1` позволит в будущем сменить формат, не читая старый.
- `MaxQuantityPerLine` — бизнес-лимит.
- `JsonOptions` — единые настройки сериализации; `camelCase` делает JSON компактнее.

#### Конструктор и `Session`

```csharp
public CartService(IHttpContextAccessor httpContextAccessor, ITreeCatalogService catalog, ILogger<CartService> logger)
```

DI передаёт три зависимости. `ILogger<CartService>` — типизированный логгер, категория логов будет `Aspnetsda.Services.CartService`.

```csharp
private ISession Session =>
    _httpContextAccessor.HttpContext?.Session
    ?? throw new InvalidOperationException("Сессия доступна только внутри HTTP-запроса.");
```

Это свойство-выражение. Если `HttpContext` или `Session` отсутствуют, выбрасывается понятное исключение. В обычном запросе они есть.

#### `GetCart`

```csharp
var cart = ReadCart();
var lines = cart.Lines
    .Select(line => new { Line = line, Product = _catalog.GetById(line.TreeId) })
    .Where(pair => pair.Product is not null)
    .Select(pair => new CartViewLine
    {
        Product = pair.Product!,
        Quantity = pair.Product!.Stock > 0
            ? Math.Clamp(pair.Line.Quantity, 1, pair.Product.Stock)
            : 0
    })
    .Where(line => line.Quantity > 0)
    .ToList();
```

Пошагово:

1. `ReadCart()` читает JSON из сессии или возвращает пустую корзину.
2. `Select` создаёт анонимный объект с строкой и товаром.
3. `Where` отбрасывает строки, если товар удалили из каталога.
4. `Select` превращает в `CartViewLine`; количество зажимается в диапазон `[1, Stock]`.
5. Если остаток 0, количество становится 0 и строка отбрасывается.
6. `ToList()` фиксирует результат.

`Math.Clamp(value, min, max)` требует `min <= max`. Поэтому сначала проверяется `Stock > 0`: иначе `Clamp(x, 1, 0)` бросил бы исключение. Это важная деталь, которую легко пропустить.

#### `Add`

1. Получает текущее представление корзины для возврата ошибок.
2. Ищет товар; нет — `Fail`.
3. Проверяет остаток; 0 — `Fail`.
4. Проверяет количество 1–10.
5. Читает корзину, ищет существующую строку.
6. Считает новое количество.
7. Проверяет, не превышает ли оно остаток и лимит.
8. Добавляет строку или обновляет количество.
9. Сохраняет и возвращает `Ok` с новым `GetCart()`.

Обратите внимание: проверки идут **до** записи. Если что-то не так, корзина не меняется.

#### `Update`

Аналогично, но не добавляет новую строку: если дерева нет в корзине, возвращает `Fail`. Это соответствует PATCH-семантике.

#### `Remove`

`cart.Lines.RemoveAll(...)` возвращает число удалённых строк. Если 0 — ошибка «нет в корзине». Если >0 — сохраняет и возвращает успех.

#### `Clear`

`Session.Remove(SessionKey)` удаляет ключ. Сама сессия остаётся, cookie не удаляется.

#### `ReadCart` и `SaveCart`

```csharp
var json = Session.GetString(SessionKey);
if (string.IsNullOrWhiteSpace(json)) return new Cart();

try
{
    var cart = JsonSerializer.Deserialize<Cart>(json, JsonOptions);
    return cart ?? new Cart();
}
catch (JsonException exception)
{
    _logger.LogWarning(exception, "...");
    Session.Remove(SessionKey);
    return new Cart();
}
```

- `GetString` возвращает `null`, если ключа нет.
- `Deserialize` может вернуть `null` для строки `"null"`, поэтому есть `?? new Cart()`.
- `JsonException` ловится: повреждённая корзина не должна ронять страницу. Она удаляется, пользователь начинает заново.
- `SaveCart` обновляет `UpdatedAtUtc`, сериализует и вызывает `SetString`.

### 7.4. `JsonOrderService`

#### Настройки JSON

```csharp
private static readonly JsonSerializerOptions JsonOptions = new()
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    Converters = { new JsonStringEnumConverter() }
};
```

- `WriteIndented` — файл читается человеком.
- `camelCase` — единый стиль с API.
- `JsonStringEnumConverter` — `DeliveryMethod` в файле хранится как `"CityDelivery"`, а не `1`.

#### Путь к файлу

```csharp
var configuredPath = configuration["Orders:FilePath"] ?? "Data/orders.json";
_filePath = Path.IsPathRooted(configuredPath)
    ? configuredPath
    : Path.Combine(environment.ContentRootPath, configuredPath);
```

- Конфигурация может задать абсолютный путь (например, `D:\data\orders.json`).
- Если путь относительный, он соединяется с корнем контента (`H:\Aspnetsda`).
- `Directory.CreateDirectory` создаёт `Data`, если её нет.

#### `CreateAsync`

```csharp
await _gate.WaitAsync(cancellationToken);
try
{
    var orders = await ReadAllAsync(cancellationToken);
    var number = GenerateNumber(orders);
    var order = new Order { ... };
    order.Total = order.Lines.Sum(line => line.LineTotal);
    orders.Add(order);
    await WriteAllAsync(orders, cancellationToken);
    return order;
}
finally
{
    _gate.Release();
}
```

- `SemaphoreSlim` с Count = 1 — асинхронный «замок». Пока один запрос пишет, второй ждёт. Без него два одновременных заказа могли бы прочитать один список и потерять один из них.
- `try/finally` гарантирует `Release`, даже если чтение/запись упали.
- `GenerateNumber` проверяет уникальность по уже существующим заказам.
- Снимок строк берётся из `cart.Lines` с текущими ценами.
- `Total` считается на сервере.
- `WriteAllAsync` пишет атомарно.

#### `ReadAllAsync`

- Если файла нет — пустой список.
- `FileStream` с `FileShare.Read` позволяет читать файл, пока другой процесс его не перезаписывает.
- `DeserializeAsync` читает поток.
- `JsonException` логируется и превращается в `InvalidOperationException` с понятным сообщением. Файл **не** перезаписывается, иначе можно потерять все заказы.

#### `WriteAllAsync`

```csharp
var temporaryPath = _filePath + ".tmp";
await using (var stream = new FileStream(temporaryPath, FileMode.Create, ...))
{
    await JsonSerializer.SerializeAsync(stream, orders, JsonOptions, cancellationToken);
}
File.Move(temporaryPath, _filePath, overwrite: true);
```

- Пишем во временный файл.
- `File.Move(..., overwrite: true)` на NTFS/Unix атомарно заменяет старый файл.
- Если приложение упадёт посреди записи, старый `orders.json` останется целым, а `.tmp` будет проигнорирован.

#### `GenerateNumber`

```csharp
var suffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(3));
var number = $"KR-{DateTime.UtcNow:yyMM}-{suffix}";
```

- 3 случайных байта = 6 hex-символов.
- `KR` — бренд, `yyMM` — месяц, суффикс — случайность.
- Проверка на коллизию; 10 попыток достаточно.
- Такой номер не раскрывает количество заказов и не позволяет перебором найти соседний.

---

## 8. Контроллеры

### 8.1. Общие принципы

- `Controller` — базовый класс для HTML-контроллеров. Даёт `View()`, `ViewData`, `TempData`, `RedirectToAction`, `Url`.
- `ControllerBase` — база для API. Даёт `Ok()`, `BadRequest()`, `NotFound()`, `Problem()`, `Created()`, но не View.
- `[ApiController]` включает автоматическую валидацию ModelState и привязку JSON.
- `[Route]` задаёт шаблон URL.
- `[HttpGet]`, `[HttpPost]` ограничивают метод.
- `[ValidateAntiForgeryToken]` проверяет CSRF.

### 8.2. `HomeController`

```csharp
public HomeController(ITreeCatalogService catalog) => _catalog = catalog;
```

Конструктор получает каталог. Контроллер создаётся на каждый запрос, сервис — singleton.

`Index`:

```csharp
var all = _catalog.GetAll();
var model = new HomeViewModel
{
    Featured = _catalog.GetFeatured(3),
    TreeCount = all.Count,
    SpeciesCount = all.Select(product => product.LatinName).Distinct().Count()
};
return View(model);
```

- `GetAll` — все 6.
- `GetFeatured(3)` — три карточки на главной.
- `SpeciesCount` — число уникальных латинских названий. Сейчас 6.
- `View(model)` ищет `Views/Home/Index.cshtml`.

`Error` возвращает View с `NoStore`, чтобы браузер не кэшировал страницу ошибки.

### 8.3. `CatalogController`

```csharp
[Route("catalog")]
public sealed class CatalogController : Controller
```

`[Route("catalog")]` задаёт префикс. `[HttpGet("")]` означает «сам `/catalog`».

```csharp
public IActionResult Index([FromQuery] string? category, [FromQuery] string? search)
```

`[FromQuery]` говорит: брать значения из строки запроса, а не из тела. Для GET это и так очевидно, но атрибут делает намерение явным.

```csharp
TreeCatalogService.TryParseCategory(category, out var parsedCategory);
var products = _catalog.GetAll(parsedCategory, search);
var allProducts = _catalog.GetAll();
```

- Неизвестная категория не ломает страницу: `parsedCategory` останется `null`.
- `allProducts` нужен для счётчиков в фильтрах.
- `Category` в модели приводится к `"conifer"`/`"deciduous"` для активной кнопки.

### 8.4. `CartController`

`Index` собирает `CartPageViewModel`: корзину и рекомендации (товары, которых ещё нет в корзине).

`Add`:

```csharp
var result = _cart.Add(treeId, quantity);
SetToast(result);
if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
    return Redirect(returnUrl);
return RedirectToAction(nameof(CatalogController.Index), "Catalog");
```

- `SetToast` кладёт сообщение и тип в `TempData`.
- `Url.IsLocalUrl` защищает от open redirect: злоумышленник не может передать `returnUrl=https://evil.example`.
- Если `returnUrl` нет — возвращаем в каталог.

`Update`, `Remove`, `Clear` — обычные POST-действия, каждое вызывает сервис и делает redirect. Это паттерн **Post/Redirect/Get**: после изменения браузер делает GET, и обновление страницы не повторяет операцию.

`SetToast`:

```csharp
TempData["ToastMessage"] = result.Message;
TempData["ToastType"] = result.IsSuccess ? "success" : "error";
```

`TempData` живёт до следующего запроса и переживает redirect. Layout читает эти ключи и рисует уведомление.

### 8.5. `CheckoutController`

`GET Index`:

- читает корзину;
- если пусто — `TempData` с ошибкой и redirect в корзину;
- иначе отдаёт `CheckoutPageViewModel`.

`POST Index`:

```csharp
public async Task<IActionResult> Index(CheckoutPageViewModel page, CancellationToken cancellationToken)
```

- Модель связывается из формы: `Form.CustomerName`, `Form.Phone` и т.д.
- `CancellationToken` автоматически привязывается к отмене запроса. Если клиент закрыл вкладку, чтение/запись файла можно прервать.

```csharp
page.Cart = _cart.GetCart();
if (page.Cart.IsEmpty)
    ModelState.AddModelError(string.Empty, "Корзина пуста...");
if (!ModelState.IsValid)
    return View(page);
```

- Корзина перечитывается с сервера, чтобы нельзя было подменить состав скрытыми полями.
- Ошибка добавляется в `ModelState` с пустым ключом — она попадёт в `asp-validation-summary="ModelOnly"`.
- Если форма невалидна, возвращается та же страница с введёнными значениями и ошибками.

```csharp
try
{
    var order = await _orders.CreateAsync(page.Form, page.Cart, cancellationToken);
    _cart.Clear();
    TempData["ToastMessage"] = ...;
    return RedirectToAction(nameof(Success), new { number = order.Number });
}
catch (InvalidOperationException exception)
{
    ModelState.AddModelError(string.Empty, exception.Message);
    return View(page);
}
```

- `CreateAsync` может бросить `InvalidOperationException`, если файл заказов повреждён.
- В этом случае показываем ошибку в форме, а не 500.
- `Clear` вызывается только после успешной записи.

`Success`:

```csharp
[HttpGet("success/{number}")]
public async Task<IActionResult> Success(string number, CancellationToken cancellationToken)
{
    var order = await _orders.GetByNumberAsync(number, cancellationToken);
    return order is null ? NotFound() : View(order);
}
```

- `{number}` — сегмент URL.
- Если заказа нет — 404.
- Иначе View с моделью `Order`.

### 8.6. `TreesApiController`

`[ApiController]`, `[Route("api/trees")]`, `[Produces("application/json")]`.

`GetAll`:

- парсит категорию;
- неизвестная → `Problem(400, ...)`;
- иначе `Ok(new TreeListResponse(...))`.

`GetById`:

- `_catalog.GetById(id)`;
- `null` → `Problem(404, ...)`;
- иначе `Ok(product)`.

`ActionResult<T>` позволяет возвращать и `T`, и `ProblemDetails`/`NotFound`, сохраняя типизацию для Swagger и читаемости.

### 8.7. `CartApiController`

`GET` — просто `Ok(_cart.GetCart())`.

`POST`:

- `[FromBody] AddCartItemRequest`;
- `[ValidateAntiForgeryToken]`;
- вызывает `_cart.Add`;
- успех → `Ok(result.Cart)`;
- ошибка → `Problem(400, title, detail)`.

`PATCH` и `DELETE` аналогичны. `DELETE /api/cart` возвращает `204 NoContent`.

### 8.8. `OrdersApiController`

`Create`:

- читает корзину;
- пустая → `Problem(400)`;
- маппит `CreateOrderRequest` в `CheckoutViewModel`;
- вызывает тот же `IOrderService`, что и HTML-форма;
- очищает корзину;
- возвращает `Created($"/api/orders/{number}", summary)`.

`Get`:

- `GetByNumberAsync`;
- `null` → `Problem(404)`;
- иначе `Ok(OrderSummaryResponse.FromOrder(order))`.

---

## 9. Razor-представления

### 9.1. Как работает Razor

- `@model Type` — тип модели.
- `@Model.Property` — вывод значения с HTML-экранированием.
- `@if`, `@foreach`, `@switch` — управляющие конструкции.
- `@{ ... }` — блок C#-кода.
- `asp-for`, `asp-action`, `asp-controller`, `asp-route-*` — **tag helpers**, которые генерируют HTML и URL.
- `@Html.AntiForgeryToken()` — скрытое поле с CSRF-токеном.
- `@await Html.PartialAsync("_TreeCard", tree)` — вставка partial-представления.

`_ViewImports.cshtml` подключает namespace и tag helpers:

```cshtml
@using Aspnetsda
@using Aspnetsda.Models
@using Aspnetsda.Services
@using Aspnetsda.ViewModels
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

Без `@addTagHelper` атрибуты `asp-controller` останутся просто текстом.

### 9.2. `_Layout.cshtml`

Верх файла:

```cshtml
@inject ICartService CartService
@{
    var cartCount = CartService.GetCart().ItemCount;
    var controller = ViewContext.RouteData.Values["controller"]?.ToString() ?? string.Empty;
    ...
}
```

- `@inject` — DI прямо в представление.
- `CartService.GetCart()` вызывается на каждой странице, чтобы показать актуальный счётчик. Это чтение из сессии, без записи.
- `controller` используется для подсветки активного пункта меню.
- `pageTitle`, `description`, `toastMessage`, `bodyClass` — локальные переменные.

Head:

- `meta charset`, `viewport`, `description`, `theme-color`;
- `title`;
- favicon;
- preload двух шрифтов;
- `fonts.css`, `site.css`;
- inline-скрипт добавляет класс `js` на `<html>`, чтобы анимации появления не мигали.

Sprite:

```html
<svg class="svg-sprite" aria-hidden="true">
  <symbol id="i-arrow">...</symbol>
  ...
</svg>
```

Символы не видны, но на них ссылаются `<use href="#i-arrow">`. Это уменьшает дублирование SVG.

Шапка:

- announcement;
- brand;
- nav;
- cart link со счётчиком;
- кнопка мобильного меню.

Мобильное меню — отдельный fixed-блок, который CSS сдвигает за экран, а JS добавляет `.is-open`.

Main: `@RenderBody()` — сюда вставляется страница.

Footer: навигация, адрес, документы, кредиты.

CSRF-форма:

```cshtml
<form id="csrf-token" class="visually-hidden" aria-hidden="true">
    @Html.AntiForgeryToken()
</form>
```

JS читает значение поля и отправляет его в заголовке. Форма скрыта, но токен и cookie создаются.

Toast:

```cshtml
@if (!string.IsNullOrWhiteSpace(toastMessage))
{
    <div class="toast toast--@toastType" ...>...</div>
}
```

`@toastType` подставляется в класс. Значение приходит из `TempData`, не от пользователя, поэтому XSS здесь нет. Тем не менее Razor всё равно экранирует вывод.

### 9.3. `_TreeCard.cshtml`

```cshtml
@model TreeProduct
@{
    var returnUrl = $"{Context.Request.Path}{Context.Request.QueryString}";
    var isSoldOut = Model.Stock <= 0;
}
```

`returnUrl` — текущий путь с query string. После добавления пользователь вернётся туда же.

`<article data-product-card ...>` несёт данные для клиентской сортировки:

- `data-category`
- `data-price`
- `data-height`
- `data-name`

`<img loading="lazy">` — браузер загружает фото при приближении к viewport. `width`/`height` задают пропорции и предотвращают скачок layout.

Форма:

```cshtml
<form method="post" asp-controller="Cart" asp-action="Add" data-add-form>
    @Html.AntiForgeryToken()
    <input type="hidden" name="treeId" value="@Model.Id" />
    <input type="hidden" name="returnUrl" value="@returnUrl" />
    <button ...>В корзину</button>
</form>
```

Без JavaScript форма отправится обычным POST и сработает `CartController.Add`. С JavaScript обработчик перехватит submit и вызовет API.

`disabled="@isSoldOut"` — Razor генерирует `disabled="disabled"` только если значение `true`.

### 9.4. `Views/Home/Index.cshtml`

Секции:

1. **Hero** — заголовок, лид, кнопки, факты, фото, штамп «1998».
2. **Ticker** — бегущая строка пород.
3. **Collection** — три избранных дерева через partial.
4. **About** — фото-арка, текст, статистика.
5. **Process** — три шага и полоса гарантий.
6. **Quote** — цитата на фоне фото.
7. **Visit** — адрес, часы, карта.
8. **Closing** — финальный CTA.

`@foreach (var tree in Model.Featured) { @await Html.PartialAsync("_TreeCard", tree) }` — три карточки.

`sections` с `id="about"`, `id="delivery"`, `id="visit"` — якоря навигации. `scroll-margin-top` в CSS учитывает липкую шапку.

### 9.5. `Views/Catalog/Index.cshtml`

- `isAll`, `isConifer`, `isDeciduous` — активная кнопка фильтра.
- `resultWord` — правильное склонение («1 дерево», «2 дерева», «5 деревьев»).
- Фильтры — ссылки `asp-route-category`, поэтому работают без JS.
- Поиск — `<form method="get">` с hidden `category`, чтобы не потерять фильтр.
- Сортировка — `<select data-catalog-sort>`; JS переставляет карточки.
- `data-catalog-grid`, `data-product-card`, `data-result-count`, `data-catalog-empty` — крючки для JS.
- Если товаров нет, Razor показывает пустое состояние.

### 9.6. `Views/Cart/Index.cshtml`

- `cart.IsEmpty` — две ветки: пустая корзина или список.
- Строка корзины: фото, категория, название, параметры, цена, количество, сумма, удаление.
- Количество — одна форма с двумя submit-кнопками:

```cshtml
<button type="submit" name="quantity" value="@(line.Quantity - 1)">−</button>
<span>@line.Quantity</span>
<button type="submit" name="quantity" value="@(line.Quantity + 1)">+</button>
```

При нажатии браузер отправляет имя `quantity` со значением конкретной кнопки. Сервер получает новое количество. Это работает без JS.

`disabled` на минусе при 1 и на плюсе при достижении остатка.

Сводка: подытог, доставка «рассчитаем», посадка «по желанию», итог, кнопка оформления, гарантии.

Рекомендации — товары, которых нет в корзине.

### 9.7. `Views/Checkout/Index.cshtml`

- `asp-validation-summary="ModelOnly"` — общие ошибки.
- `asp-for="Form.CustomerName"` — name/id/значение/атрибуты валидации.
- `asp-validation-for` — span для ошибки поля.
- Radio-карточки способа получения. `asp-for="Form.DeliveryMethod"` + `value="@DeliveryMethod.Pickup"`.
- `:has(input:checked)` в CSS подсвечивает выбранную карточку.
- Чекбокс согласия с кастомным квадратом.
- Сводка справа: позиции, суммы, предупреждение об оплате после осмотра.

### 9.8. `Views/Checkout/Success.cshtml`

- `firstName` — первое слово имени.
- `deliveryLabel` — switch.
- `itemCount` — сумма количеств.
- Hero с номером заказа.
- Карточка состава и следующей информацией.
- Три шага.
- Блок «Сохраните номер».

### 9.9. `Views/Home/Error.cshtml`

Простая страница без модели. Нужна для `UseExceptionHandler`.

---

## 10. CSS

### 10.1. Дизайн-токены

```css
:root {
    --forest: #082b1f;
    --forest-deep: #051d15;
    --emerald: #176a4f;
    --sage: #9fc4a8;
    --cream: #f3f0e5;
    --ink: #10251b;
    --serif: 'Cormorant Garamond', Georgia, serif;
    --sans: 'Manrope', 'Segoe UI', sans-serif;
    --ease: cubic-bezier(.22, 1, .36, 1);
    --gutter: clamp(22px, 5vw, 84px);
}
```

- CSS-переменные задают палитру в одном месте.
- `--serif`/`--sans` — локальные шрифты.
- `--ease` — общая кривая анимации.
- `--gutter` — адаптивный отступ через `clamp`.
- `--page` — максимальная ширина контента.

### 10.2. Сброс и типографика

- `box-sizing: border-box` — padding входит в ширину.
- `body` — кремовый фон, тёмно-зелёный текст, Manrope.
- `body::before` — тонкая SVG-текстура поверх страницы, `pointer-events: none`.
- `img { display:block; max-width:100%; height:auto; }` — картинки не выходят за контейнер и сохраняют пропорции.
- `[id] { scroll-margin-top: 104px; }` — якоря не прячутся под липкой шапкой.

### 10.3. Сетки

- `.section` — ширина `min(1600px,100%)`, отступы `clamp`.
- `.section-head` — flex между заголовком и описанием.
- `.tree-grid` — CSS Grid, 3 колонки; на 1200px — 2, на 760px — 1.
- `.about__inner` — 2 колонки, на 1000px — 1.
- `.process__grid` — 3 колонки, на мобильных — вертикальный список.
- `.cart-layout` — `1fr 370px`, на 1000px — 1 колонка.
- `.checkout-layout` — `1fr 390px`, на 1000px — 1 колонка.
- `.success-content` — 2 колонки, на мобильных — 1.

### 10.4. Hero

- `min-height: calc(100svh - 118px)` — почти весь экран за вычетом шапки и announcement.
- Сетка 54/46.
- `.hero__title` — `clamp(62px, 7.5vw, 128px)`, `line-height: .82`.
- `.hero__media img` — `object-fit: cover`.
- `.hero__media-shade` — градиенты, чтобы текст слева читался.
- `.hero__stamp` — стеклянная карточка с `backdrop-filter`.
- `.hero__scroll` — анимированная стрелка.

### 10.5. Карточки

- `.tree-card__media` — `aspect-ratio: 4/5`.
- `img` — `object-fit: cover`, `transform: scale` при hover.
- overlay-градиент снизу.
- badges — абсолютное позиционирование.
- `.tree-card__meta` — flex-строка с разделителями.
- `.add-button` — pill, hover инвертирует цвета.

### 10.6. Остальные секции

- About — тёмный фон, арка `border-radius: 240px 240px 2px 2px`, статистика, кольца на фоне.
- Process — кремовый фон, колонки с номерами и иконками.
- Care strip — тёмная полоса с тремя гарантиями.
- Quote — фото на фоне, градиентный overlay, крупная цитата.
- Visit — две колонки, карточка с контактами и декоративная карта.
- Closing — тёмный финальный экран с огромным заголовком.
- Footer — 4 колонки, нижняя строка с копирайтом.

### 10.7. Формы

- `.field` — label + input + error.
- `input/textarea` — прозрачный фон, тонкая рамка, фокус — изумруд.
- `.validation-summary` — красноватый блок.
- `.delivery-option` — radio-карточка; `:has(input:checked)` меняет рамку и фон.
- `.checkbox` — скрытый input + кастомный квадрат.
- `.quantity-form` — pill с кнопками.
- `.search-field` — нижняя граница, иконка, кнопка.

### 10.8. Адаптивность

- 1200px: 2 колонки карточек, формы уже.
- 1000px: скрывается desktop-nav, появляется бургер; hero в одну колонку; about/process/cart/checkout — в одну.
- 760px: уменьшаются отступы и заголовки, карточки в одну колонку, форма в одну колонку.
- 520px: мелкие детали, footer в одну колонку.
- `prefers-reduced-motion` отключает анимации.

### 10.9. Анимации

- `@keyframes ticker` — бесконечная бегущая строка. Дублированный список + `translateX(-50%)` создают бесшовность.
- `@keyframes bob` — стрелка вниз.
- `@keyframes count-pop` — счётчик корзины.
- `@keyframes toast-in/out`.
- `.js [data-reveal]` — появление при скролле через IntersectionObserver.

---

## 11. JavaScript

Файл `wwwroot/js/site.js` — IIFE:

```js
(() => {
    'use strict';
    ...
})();
```

- Обёртка не даёт переменным попасть в глобальную область.
- `'use strict'` включает строгий режим.

### 11.1. Утилиты

```js
const $ = (selector, root = document) => root.querySelector(selector);
const $$ = (selector, root = document) => Array.from(root.querySelectorAll(selector));
```

Короткие обёртки над `querySelector`/`querySelectorAll`. `Array.from` превращает NodeList в массив, чтобы работали `forEach`, `sort`, `map`.

### 11.2. Toast

- `removeToast` добавляет `.is-leaving`, через 320 мс удаляет.
- `showToast` создаёт div, безопасно вставляет текст через `textContent`, добавляет кнопку закрытия, автоматически скрывает через 5,2 с.
- Серверный toast закрывается по кнопке или через 6,5 с.

Почему `textContent`, а не `innerHTML` для сообщения: текст может содержать пользовательские данные (например, название товара), и `innerHTML` создал бы XSS.

### 11.3. CSRF

```js
function csrfToken() {
    const input = $('#csrf-token input[name="__RequestVerificationToken"]');
    return input ? input.value : '';
}
```

Читает токен из скрытой формы в layout.

### 11.4. Счётчик

```js
function updateCartCount(count) {
    $$('[data-cart-count]').forEach((node) => {
        node.textContent = String(count);
        node.classList.toggle('is-empty', count === 0);
        node.classList.remove('is-bumped');
        void node.offsetWidth;
        node.classList.add('is-bumped');
    });
}
```

- Обновляет все счётчики (в шапке и мобильном меню).
- `toggle('is-empty', count === 0)` добавляет/убирает класс.
- `void node.offsetWidth` заставляет браузер пересчитать layout, чтобы анимация запустилась повторно.

### 11.5. Добавление в корзину

`bindAddToCart`:

1. Находит все формы `[data-add-form]`.
2. На submit:
   - если страница корзины — не перехватывает (пусть работает обычный POST);
   - если нет `fetch` — не перехватывает;
   - отменяет стандартную отправку;
   - берёт кнопку, исходный текст, `treeId`.
3. Отправляет POST `/api/cart/items` с JSON и заголовком CSRF.
4. Если ответ не ok — показывает `detail`/`title` из ProblemDetails.
5. Если ok — обновляет счётчик, временно пишет «Добавлено», показывает toast.
6. В `finally` возвращает кнопку в рабочее состояние.

`Promise.all` в тестах не используется, это клиентский код. Ошибки сети ловятся `try/catch`.

### 11.6. Шапка

```js
const onScroll = () => header.classList.toggle('is-scrolled', window.scrollY > 8);
```

Добавляет тень/границу после прокрутки. `{ passive: true }` улучшает производительность.

### 11.7. Мобильное меню

- open: `.is-open`, `aria-hidden=false`, `aria-expanded=true`, `body.menu-open`, фокус на кнопку закрытия.
- close: обратные действия, фокус возвращается на бургер.
- клик по ссылке закрывает меню.
- Escape закрывает.

`body.menu-open` запрещает прокрутку фона.

### 11.8. Каталог

- `cards`, `originalOrder` — исходный порядок.
- `plural` — склонение.
- `applySearch`:
  - читает строку;
  - для каждой карточки собирает `data-name` + текст;
  - скрывает несовпавшие;
  - обновляет счётчик, слово и пустое состояние.
- поиск с debounce 120 мс.
- сортировка:
  - `default` — по исходному индексу;
  - `price-asc`/`price-desc` — по `data-price`;
  - `height-desc` — по `data-height`;
  - `grid.appendChild` перемещает узлы.

### 11.9. Подтверждения

```js
$$('form[data-confirm]').forEach((form) => {
    form.addEventListener('submit', (event) => {
        if (!window.confirm(form.dataset.confirm)) event.preventDefault();
    });
});
```

Используется для очистки корзины.

### 11.10. Появление

- Если нет `IntersectionObserver` или пользователь просит уменьшить движение — все элементы сразу видимы.
- Иначе observer добавляет `.is-visible` при пересечении 12% и отписывается.
- Задержка из `data-reveal-delay` задаётся в `transitionDelay`.

---

## 12. Данные и сценарии

### 12.1. Добавление без JavaScript

1. Пользователь нажимает «В корзину».
2. Браузер отправляет POST `/cart/add` с полями `treeId`, `quantity`, `returnUrl` и `__RequestVerificationToken`.
3. `CartController.Add` вызывает `CartService.Add`.
4. `TempData` сохраняет сообщение.
5. Redirect на `/catalog`.
6. Layout читает `TempData` и показывает toast.
7. Счётчик в шапке берётся из `CartService.GetCart()`.

### 12.2. Добавление с JavaScript

1. `submit` перехвачен.
2. `fetch` POST `/api/cart/items` с JSON.
3. `CartApiController.Add` вызывает тот же сервис.
4. Возвращается `CartView`.
5. JS обновляет счётчик без перезагрузки.
6. Toast показывает название дерева.

Оба пути используют один сервис — поведение одинаковое.

### 12.3. Оформление

См. раздел 1.6. Важно: HTML-форма и API используют один `JsonOrderService`, но разные входные DTO. Это позволяет менять форму, не ломая API.

---

## 13. Тестирование

`scripts/smoke-test.ps1`:

- создаёт `WebRequestSession`;
- получает CSRF-токен с главной;
- проверяет страницы;
- проверяет API каталога, 400/404;
- добавляет, дублирует, меняет, удаляет товар;
- проверяет отказ без CSRF;
- оформляет заказ, проверяет номер, сумму, очистку корзины, файл.

Запуск:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test.ps1
```

Ожидается 21 успешная проверка.

Особенность PowerShell 5.1: `WebRequestSession` запоминает заголовки предыдущего запроса. Поэтому для проверки CSRF используется свежая сессия без заголовка. В браузере такого поведения нет.

---

## 14. Безопасность

| Угроза | Мера |
|---|---|
| Подмена цены | цена берётся из каталога, не из формы |
| CSRF | antiforgery-токен на формах и API |
| XSS | Razor экранирует вывод; JS использует `textContent` |
| Open redirect | `Url.IsLocalUrl` |
| Кража cookie | `HttpOnly`, `SameSite=Lax` |
| Перебор заказов | случайный номер из 6 hex-символов |
| Потеря заказов | семафор + атомарная запись |
| Отрицательное количество | `[Range]` + проверки сервиса |
| Превышение остатка | сравнение с `Stock` |
| Утечка персональных данных через API | `OrderSummaryResponse` без контактов |

Ограничения учебного проекта: нет аутентификации, платежей, rate limiting, HTTPS-сертификата, БД и резервного копирования.

---

## 15. Как расширять

### Добавить дерево

1. Добавьте `new TreeProduct { ... }` в `TreeCatalogService.Products`.
2. Положите фото в `wwwroot/images/products/`.
3. Укажите `Image = "/images/products/имя.jpg"`.
4. Обновите `CREDITS.md`, если фото не ваше.

### Добавить категорию

1. Добавьте значение в `TreeCategory`.
2. Добавьте подпись в `CategoryLabel`/`CategoryCode`.
3. Расширьте `TryParseCategory`.
4. Добавьте кнопку фильтра в каталог.
5. Добавьте счётчик в `CatalogViewModel`.

### Добавить страницу

1. Создайте action в контроллере.
2. Создайте `Views/{Controller}/{Action}.cshtml`.
3. Добавьте ссылку в `_Layout.cshtml`.
4. При необходимости создайте ViewModel.

### Перейти на базу данных

1. Добавьте EF Core и `DbContext`.
2. Замените `TreeCatalogService` на репозиторий.
3. Замените `JsonOrderService` на `OrderRepository`.
4. Контроллеры не меняются, если интерфейсы сохранить.

### Добавить аутентификацию

1. Подключите ASP.NET Core Identity.
2. Закройте админские действия `[Authorize]`.
3. Для API используйте cookie или JWT.
4. Не храните пароли вручную.

---

## 16. Отладка

| Симптом | Причина | Решение |
|---|---|---|
| `dotnet` не найден | SDK не в PATH | запустить `run.cmd` или добавить `%USERPROFILE%\.dotnet` |
| Порт занят | другой процесс | `dotnet run --urls http://localhost:5081` |
| 400 на POST API | нет CSRF-токена | взять токен со страницы и передать заголовок |
| 400 на форме | не заполнены поля | смотреть `asp-validation-for` и `ModelState` |
| 404 на `/catalog` | не сработала атрибутная маршрутизация | проверить `[Route]` и `MapControllers()` |
| Корзина пуста после перезапуска | сессия в памяти | это ожидаемо; для продакшена — Redis |
| Фото не видно | неверный путь | проверить `wwwroot/images/...` и регистр |
| Заказ не сохраняется | нет прав на запись `Data` | проверить ACL/диск |
| `Data/orders.json` повреждён | ручное редактирование | исправить JSON или удалить файл (потеря заказов) |

---

## 17. Глоссарий

- **ASP.NET Core** — кроссплатформенный веб-фреймворк Microsoft.
- **MVC** — Model-View-Controller.
- **Razor** — шаблонизатор `.cshtml`.
- **DI** — Dependency Injection, внедрение зависимостей.
- **Middleware** — звено конвейера обработки запроса.
- **Model binding** — сопоставление полей запроса со свойствами модели.
- **ModelState** — результат валидации модели.
- **DataAnnotations** — атрибуты валидации (`[Required]`, `[Range]`).
- **Tag helper** — серверный атрибут Razor (`asp-for`).
- **TempData** — данные, живущие до следующего запроса.
- **Session** — серверное хранилище, привязанное к cookie.
- **CSRF** — межсайтовая подделка запроса.
- **Antiforgery token** — токен, защищающий от CSRF.
- **Singleton / Scoped / Transient** — время жизни DI-объекта.
- **DTO** — Data Transfer Object, объект для передачи данных.
- **JSON** — текстовый формат обмена данными.
- **ProblemDetails** — стандартный формат ошибок API.
- **Атомарная запись** — замена файла целиком, без частично записанного состояния.

---

## 18. Итог

Проект намеренно небольшой, но в нём есть всё, что нужно для понимания ASP.NET Core MVC:

- DI и время жизни сервисов;
- middleware и маршрутизация;
- контроллеры и Razor;
- model binding и валидация;
- сессия и TempData;
- antiforgery и базовая безопасность;
- JSON API и ProblemDetails;
- работа с файлом и асинхронность;
- прогрессивное улучшение: сайт работает без JavaScript.

Дальше можно двигаться в сторону базы данных, аутентификации, платежей и настоящего продакшена. Главное — сохранить разделение слоёв: контроллер отвечает за HTTP, сервис — за бизнес-логику, модель — за данные.
