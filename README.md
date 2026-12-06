# КРОНА — веб-сервис питомника деревьев на ASP.NET Core 8

Учебный интернет-магазин взрослых деревьев: четыре страницы, корзина в сессии, оформление заказа, JSON API и полностью локальный дизайн в зелёно-изумрудной лесной палитре.

Проект вдохновлён [ForestInventory](https://github.com/4sqc4/ForestInventory) (Flask + SQLite), но написан заново на **C# / ASP.NET Core 8 MVC**. Это не построчный перевод Flask-кода: здесь другая архитектура — контроллеры, сервисы, DI-контейнер, сессия, antiforgery-защита и Razor-представления.

![Главная страница КРОНА](docs/screenshots/home.jpg)

---

## Содержание

- [Что умеет сайт](#что-умеет-сайт)
- [Страницы](#страницы)
- [Быстрый старт](#быстрый-старт)
- [API](#api)
- [Как устроен проект](#как-устроен-проект)
- [Корзина и заказ](#корзина-и-заказ)
- [Документация по коду](#документация-по-коду)
- [Тестирование](#тестирование)
- [Безопасность](#безопасность)
- [Фото и лицензии](#фото-и-лицензии)

---

## Что умеет сайт

- **Каталог из 6 деревьев**: сосна, берёза, ель, дуб, лиственница, пихта. У каждого — латинское название, высота, возраст, цена, остаток, описание и фото.
- **Фильтрация и поиск без JavaScript**: `/catalog?category=conifer&search=сосна` обрабатывается на сервере. Сортировка и живой поиск дополнительно работают на клиенте.
- **Корзина в сессии**: добавление, изменение количества, удаление, очистка. Данные не теряются при переходе между страницами и переживают перезапуск браузера в пределах сессии.
- **Оформление заказа** с серверной валидацией: имя, телефон, email, город, адрес, способ получения, комментарий и согласие на обработку данных.
- **Сохранение заказов** в `Data/orders.json` с атомарной записью и защитой от одновременных запросов.
- **Страница подтверждения** с номером заказа, составом и следующими шагами.
- **JSON API** для каталога, корзины и заказов.
- **Адаптивный дизайн**: от 390 px до широких мониторов, мобильное меню, анимации с поддержкой `prefers-reduced-motion`.
- **Работа без JavaScript**: формы добавления, изменения количества, удаления и оформления заказа работают как обычные HTML-формы. JavaScript только ускоряет интерфейс.

### Скриншоты

| Главная | Каталог |
|---|---|
| ![Главная](docs/screenshots/home.jpg) | ![Каталог](docs/screenshots/catalog.jpg) |

| Корзина | Оформление |
|---|---|
| ![Корзина](docs/screenshots/cart.jpg) | ![Оформление](docs/screenshots/checkout.jpg) |

| Заказ принят | Мобильная версия |
|---|---|
| ![Успех](docs/screenshots/success.jpg) | ![Мобильная главная](docs/screenshots/home-mobile.jpg) |

| Мобильный каталог | Мобильное меню |
|---|---|
| ![Мобильный каталог](docs/screenshots/catalog-mobile.jpg) | ![Мобильное меню](docs/screenshots/mobile-menu.jpg) |

---

## Страницы

| URL | Что показывает |
|---|---|
| `/` | Главная: hero, коллекция, история питомника, процесс, отзыв-цитата, визит, подвал |
| `/catalog` | Каталог с фильтрами по категории и поиском; `?category=conifer\|deciduous&search=...` |
| `/cart` | Корзина: состав, количество, итог, рекомендации |
| `/checkout` | Форма оформления заказа и сводка |
| `/checkout/success/{number}` | Подтверждение заказа по номеру вида `KR-2612-AB12CD` |

Четыре основные страницы — главная, каталог, корзина и оформление. Страница успеха — состояние четвёртой страницы, а не отдельный раздел навигации.

---

## Быстрый старт

### Требования

- .NET SDK **8.0** (проверено на 8.0.428)
- Windows, Linux или macOS
- Git — по желанию

### Windows: одной командой

```bat
run.cmd
```

Скрипт найдёт SDK в `PATH` или в `%USERPROFILE%\.dotnet` и запустит проект. Откройте адрес:

```text
http://localhost:5080
```

### PowerShell-скрипт

```powershell
.\scripts\run.ps1
```

Дополнительные аргументы передаются в `dotnet run`, например `.\scripts\run.ps1 --urls http://127.0.0.1:5081`.

### Вручную

```powershell
dotnet restore
dotnet run --launch-profile http
```

Или:

```powershell
dotnet run --urls http://localhost:5080
```

### Linux / macOS

```bash
dotnet restore
dotnet run --launch-profile http
```

### Проверка сборки

```powershell
dotnet build
```

Ожидаемый результат: `Сборка успешно завершена`, 0 предупреждений, 0 ошибок.

---

## API

Базовый адрес: `http://localhost:5080`.

| Метод | Путь | Назначение | CSRF |
|---|---|---|---|
| `GET` | `/api/trees` | Все деревья; параметры `category`, `search` | Нет |
| `GET` | `/api/trees/{id}` | Одно дерево по id | Нет |
| `GET` | `/api/cart` | Текущая корзина и итог | Нет |
| `POST` | `/api/cart/items` | Добавить `{ "treeId": 1, "quantity": 1 }` | Да |
| `PATCH` | `/api/cart/items/{treeId}` | Изменить `{ "quantity": 3 }` | Да |
| `DELETE` | `/api/cart/items/{treeId}` | Убрать дерево | Да |
| `DELETE` | `/api/cart` | Очистить корзину | Да |
| `POST` | `/api/orders` | Оформить текущую корзину | Да |
| `GET` | `/api/orders/{number}` | Краткая информация о заказе | Нет |

Пример:

```powershell
# 1. Получить каталог
curl.exe "http://localhost:5080/api/trees?category=conifer"

# 2. Для изменения корзины нужен anti-forgery-токен из HTML-страницы
$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$html = (Invoke-WebRequest "http://localhost:5080/" -WebSession $session -UseBasicParsing).Content
$token = [regex]::Match($html, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value

# 3. Добавить дерево
Invoke-RestMethod "http://localhost:5080/api/cart/items" `
  -Method Post `
  -WebSession $session `
  -Headers @{ RequestVerificationToken = $token } `
  -ContentType "application/json" `
  -Body '{"treeId":1,"quantity":1}'
```

Полное описание с кодами ответов и примерами — в [docs/API.md](docs/API.md).

---

## Как устроен проект

```text
Aspnetsda/
├── Controllers/
│   ├── HomeController.cs          # главная и страница ошибки
│   ├── CatalogController.cs       # каталог, серверная фильтрация
│   ├── CartController.cs          # страница корзины + HTML-формы
│   ├── CheckoutController.cs      # форма и подтверждение заказа
│   └── Api/
│       ├── TreesApiController.cs  # GET /api/trees
│       ├── CartApiController.cs   # /api/cart
│       └── OrdersApiController.cs # /api/orders
├── Models/
│   ├── TreeProduct.cs             # дерево + enum категории
│   ├── Cart.cs / CartView.cs      # хранение и отображение корзины
│   ├── CheckoutViewModel.cs       # поля формы + DataAnnotations
│   ├── Order.cs                   # заказ и снимок позиций
│   └── Api/ApiContracts.cs        # DTO для JSON API
├── Services/
│   ├── TreeCatalogService.cs      # каталог в памяти
│   ├── CartService.cs             # корзина в сессии
│   └── JsonOrderService.cs        # заказы в JSON-файле
├── Validation/
│   └── MustBeTrueAttribute.cs     # обязательный чекбокс
├── ViewModels/
│   └── PageViewModels.cs          # модели страниц
├── Views/                         # Razor-представления
├── wwwroot/
│   ├── css/site.css               # вся визуальная система
│   ├── js/site.js                 # прогрессивные улучшения
│   ├── fonts/                     # локальные Cormorant + Manrope
│   └── images/                    # фото деревьев и фоны
├── Data/orders.json               # создаётся при первом заказе (gitignored)
├── docs/                          # документация и скриншоты
├── scripts/smoke-test.ps1         # сквозной тест API
├── Program.cs                     # DI, middleware, маршруты
├── appsettings.json               # путь к файлу заказов
└── run.cmd                        # запуск на Windows
```

### Схема

```text
                    ┌─────────────────────┐
HTTP-запрос ──────► │  ASP.NET Core 8     │
                    │  Middleware pipeline│
                    └──────────┬──────────┘
                               │
              ┌────────────────┴────────────────┐
              │                                 │
        MVC Controller                     API Controller
              │                                 │
        Razor View                         JSON-ответ
              │                                 │
              └──────────────┬──────────────────┘
                             │
                     ┌───────▼────────┐
                     │   Services     │
                     ├────────────────┤
                     │ TreeCatalog    │  singleton, in-memory
                     │ CartService    │  scoped, ISession
                     │ JsonOrderService│ singleton + SemaphoreSlim
                     └───────┬────────┘
                             │
                 ┌───────────┴────────────┐
                 │                        │
          ISession (корзина)       Data/orders.json (заказы)
```

Ключевая идея: **контроллер не хранит данные сам**. Он принимает HTTP-запрос, вызывает сервис и выбирает, что вернуть — HTML или JSON. Каталог, корзина и заказы живут в отдельных классах, поэтому их можно тестировать и заменять независимо.

---

## Корзина и заказ

### Почему корзина в сессии, а не в localStorage

В сессии хранятся только `treeId` и `quantity`:

```json
{
  "lines": [{ "treeId": 1, "quantity": 2 }],
  "updatedAtUtc": "2026-12-06T16:00:00Z"
}
```

Цена и название **не** сохраняются в браузере. При каждом чтении корзины сервер берёт актуальные данные из каталога и сам считает сумму. Пользователь не может подменить цену через DevTools.

Серверная сессия защищена cookie `.krona.session` с `HttpOnly`, `SameSite=Lax` и сроком жизни 7 дней.

### Жизненный цикл заказа

1. Пользователь добавляет дерево: `POST /cart/add` (без JS) или `POST /api/cart/items` (с JS).
2. `CartService` проверяет остаток и лимит 10 деревьев одного вида.
3. На `/checkout` контроллер заново читает корзину с сервера, а не доверяет скрытым полям.
4. `CheckoutViewModel` валидируется через DataAnnotations.
5. `JsonOrderService` создаёт снимок цен и названий, считает итог и атомарно пишет `Data/orders.json`.
6. Корзина очищается, пользователь попадает на `/checkout/success/{number}`.

### Формат заказа

```json
{
  "number": "KR-2612-AB12CD",
  "createdAtUtc": "2026-12-06T16:00:00Z",
  "status": "Новый",
  "customerName": "Анна Смирнова",
  "phone": "+7 (999) 123-45-67",
  "email": "anna@example.com",
  "city": "Москва",
  "address": "ул. Лесная, 12",
  "deliveryMethod": "CityDelivery",
  "comment": "Нужна посадка под ключ",
  "lines": [
    {
      "treeId": 1,
      "name": "Сосна обыкновенная",
      "latinName": "Pinus sylvestris",
      "unitPrice": 18900,
      "quantity": 1
    }
  ],
  "total": 18900
}
```

`Data/orders.json` исключён из Git: там персональные данные. Для учебного запуска файл создаётся автоматически.

---

## Документация по коду

| Документ | Что внутри |
|---|---|
| [docs/CODE_GUIDE.md](docs/CODE_GUIDE.md) | Подробный разбор архитектуры, каждого C#-файла, Razor-страниц, CSS-блоков и JS-функций |
| [docs/CODE_GUIDE.docx](docs/CODE_GUIDE.docx) | Тот же разбор в виде оформленного Word-документа |
| [docs/CODE_GUIDE.pdf](docs/CODE_GUIDE.pdf) | PDF-версия для чтения с телефона |
| [docs/API.md](docs/API.md) | Контракты API, коды ответов, CSRF, примеры |
| [CREDITS.md](CREDITS.md) | Авторы фотографий, лицензии, шрифты |

В `CODE_GUIDE.md` разобрано:

- что происходит от нажатия кнопки до записи заказа;
- каждая строка `Program.cs`;
- каждый класс, метод и LINQ-запрос сервисов;
- каждое действие контроллеров и его коды ответов;
- каждая Razor-страница: циклы, условия, tag helpers, antiforgery;
- каждая функция `site.js`;
- назначение CSS-переменных, сеток, карточек, адаптивных правил;
- как добавить новое дерево, страницу или эндпоинт;
- типичные ошибки и способы их отладки.

---

## Тестирование

### Smoke-тест API

Приложение должно быть запущено:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test.ps1
```

Скрипт проверяет:

- доступность страниц;
- каталог, фильтр, поиск, 400 и 404;
- добавление, повторное добавление, изменение и удаление в корзине;
- отказ при POST без anti-forgery-токена;
- оформление заказа, номер, итог, очистку корзины;
- наличие `Data/orders.json`.

Ожидаемый финал:

```text
Пройдено: 21
Провалено: 0
```

### Ручной чек-лист

- [ ] Открыть `/`, проверить hero и мобильное меню.
- [ ] На `/catalog` нажать «В корзину» — счётчик в шапке увеличивается без перезагрузки.
- [ ] Перейти в `/cart`, изменить количество кнопками `−` / `+`.
- [ ] Нажать «Оформить заказ», отправить пустую форму — увидеть ошибки валидации.
- [ ] Заполнить форму и подтвердить — попасть на страницу с номером.
- [ ] Проверить `Data/orders.json`.
- [ ] Отключить JavaScript и повторить добавление/удаление — формы должны работать.

---

## Безопасность

Учебный проект, но базовые меры соблюдены:

- **Anti-forgery (CSRF)** на всех изменяющих HTML-формах и API-методах: `[ValidateAntiForgeryToken]`.
- **Серверная валидация** через DataAnnotations; клиентским данным не доверяем.
- **Серверный расчёт цены**: сумма берётся из каталога, а не из формы.
- **HttpOnly-сессия** и `SameSite=Lax`.
- **Защита от open redirect** в `CartController.Add`: `Url.IsLocalUrl(returnUrl)`.
- **Экранирование Razor** по умолчанию: `@Model.Name` кодирует HTML.
- **Ограничение количества** (1–10) и проверка остатка.
- **Атомарная запись заказов** через временный файл и `File.Move`.
- **Случайный номер заказа** (6 hex-символов), чтобы нельзя было перебрать соседние заказы.
- **API не отдаёт персональные данные** в `GET /api/orders/{number}` — только состав, сумму и статус.

Что стоит добавить в реальном проекте: базу данных, аутентификацию администратора, HTTPS, rate limiting, журнал аудита, платежи, email-уведомления и хранение сессий в Redis.

---

## Фото и лицензии

Все фотографии взяты с Wikimedia Commons под лицензиями Creative Commons и используются с указанием авторов. Подробности — в [CREDITS.md](CREDITS.md).

Шрифты **Cormorant Garamond** и **Manrope** распространяются по SIL Open Font License и лежат локально в `wwwroot/fonts` — сайт не зависит от Google Fonts во время работы.

---

## Учебный контекст

Проект показывает переход от простого Flask-приложения к ASP.NET Core:

| ForestInventory (Flask) | КРОНА (ASP.NET Core) |
|---|---|
| `app.py`, функции-обработчики | контроллеры и actions |
| `render_template` | Razor Views |
| `sqlite3` | сервис + JSON-файл (в учебных целях) |
| `session` | `ISession` + `CartService` |
| ручная проверка формы | DataAnnotations + ModelState |
| Flask flash | `TempData` |
| JSON вручную | `System.Text.Json` + typed DTO |

---

## Лицензия

Код — [MIT](LICENSE). Фотографии — по лицензиям из [CREDITS.md](CREDITS.md).
