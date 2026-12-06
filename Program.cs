using System.Globalization;
using System.Text.Json.Serialization;
using Aspnetsda.Services;
using Microsoft.AspNetCore.Http;

// =============================================================================
//  Program.cs — точка входа ASP.NET Core-приложения.
//
//  Здесь нет класса Program и метода Main: используется синтаксис top-level
//  statements. Компилятор сам создаёт невидимый Program.Main и переносит туда
//  весь код файла. Порядок строк принципиален: сначала создаётся builder,
//  затем регистрируются сервисы, потом строится приложение (app), после чего
//  настраивается конвейер middleware и вызывается app.Run().
// =============================================================================

var builder = WebApplication.CreateBuilder(args);

// -----------------------------------------------------------------------------
//  1. КУЛЬТУРА
//  Русская культура нужна для формата чисел и дат: 18 900 вместо 18900,
//  «06.12.2026» вместо «12/6/2026». На JSON это не влияет — System.Text.Json
//  всегда сериализует decimal в инвариантном формате, как требует стандарт.
// -----------------------------------------------------------------------------
var ruRu = new CultureInfo("ru-RU");
CultureInfo.DefaultThreadCurrentCulture = ruRu;
CultureInfo.DefaultThreadCurrentUICulture = ruRu;

// -----------------------------------------------------------------------------
//  2. СЕРВИСЫ (DI-КОНТЕЙНЕР)
//  ASP.NET Core создаёт объекты сам и передаёт их в конструкторы контроллеров.
//  Регистрация определяет время жизни объекта:
//    AddSingleton  — один экземпляр на всё приложение;
//    AddScoped     — один экземпляр на HTTP-запрос;
//    AddTransient  — новый экземпляр при каждом запросе зависимости.
// -----------------------------------------------------------------------------

// Подключаем MVC: контроллеры, Razor-представления, model binding и валидацию.
builder.Services
    .AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // Перечисления в JSON выводим строками ("Conifer", а не 0).
        // Так API понятнее для человека и устойчивее к перестановке значений enum.
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// IHttpContextAccessor даёт сервисам доступ к текущему HttpContext (и сессии).
builder.Services.AddHttpContextAccessor();

// Сессия хранится в памяти процесса. Для учебного проекта этого достаточно.
// В продакшене стоит вынести сессию в Redis или другую распределённую систему.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".krona.session";
    options.Cookie.HttpOnly = true;      // JavaScript не может прочитать cookie.
    options.Cookie.IsEssential = true;   // Cookie нужна для работы корзины.
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.IdleTimeout = TimeSpan.FromDays(7);
});

// Каталог деревьев неизменяем, поэтому один экземпляр на всё приложение.
builder.Services.AddSingleton<ITreeCatalogService, TreeCatalogService>();

// Корзина живёт в сессии конкретного пользователя → scoped на HTTP-запрос.
builder.Services.AddScoped<ICartService, CartService>();

// Сервис заказов пишет файл и использует семафор → singleton, чтобы семафор
// был общим для всех запросов, а не создавался заново на каждый запрос.
builder.Services.AddSingleton<IOrderService, JsonOrderService>();

var app = builder.Build();

// -----------------------------------------------------------------------------
//  3. MIDDLEWARE — конвейер обработки HTTP-запроса.
//  Запрос проходит сверху вниз, ответ возвращается снизу вверх. Порядок важен:
//  статические файлы обрабатываются до маршрутизации, сессия — до контроллеров.
// -----------------------------------------------------------------------------

if (app.Environment.IsDevelopment())
{
    // Подробная страница ошибки с стектрейсом — только для разработки.
    app.UseDeveloperExceptionPage();
}
else
{
    // В продакшене показываем аккуратную страницу /Home/Error без деталей.
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// CSS, JS, картинки и шрифты отдаются напрямую из wwwroot, без контроллера.
app.UseStaticFiles();

app.UseRouting();

// Сессия должна быть подключена до контроллеров, которые её читают.
app.UseSession();

app.UseAuthorization();

// Маршруты атрибутного типа: [Route("api/trees")] в API-контроллерах.
app.MapControllers();

// Классический MVC-маршрут: /Catalog/Index, /Cart/Index и т.п.
// Адреса вида "/" и "/catalog" задаются атрибутами [Route] в контроллерах.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
