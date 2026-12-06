# API КРОНА

Базовый URL локального запуска:

```text
http://localhost:5080
```

API отдаёт JSON в `camelCase`. Перечисления сериализуются строками: `category` → `"Conifer"` / `"Deciduous"`, `deliveryMethod` → `"Pickup"` / `"CityDelivery"` / `"Intercity"`.

Все изменяющие запросы (`POST`, `PATCH`, `DELETE`) защищены от CSRF. Нужно передать заголовок `RequestVerificationToken` со значением из скрытого поля `__RequestVerificationToken` на любой HTML-странице. Cookie сессии и antiforgery-cookie должны быть теми же, что и при получении токена.

---

## Оглавление

- [Каталог](#каталог)
  - [GET /api/trees](#get-apitrees)
  - [GET /api/trees/{id}](#get-apitreesid)
- [Корзина](#корзина)
  - [GET /api/cart](#get-apicart)
  - [POST /api/cart/items](#post-apicartitems)
  - [PATCH /api/cart/items/{treeId}](#patch-apicartitemstreeid)
  - [DELETE /api/cart/items/{treeId}](#delete-apicartitemstreeid)
  - [DELETE /api/cart](#delete-apicart)
- [Заказы](#заказы)
  - [POST /api/orders](#post-apiorders)
  - [GET /api/orders/{number}](#get-apiordersnumber)
- [Ошибки](#ошибки)
- [Ограничения](#ограничения)
- [Полный сценарий](#полный-сценарий)

---

## Каталог

### GET /api/trees

Возвращает все деревья. Поддерживает фильтр по категории и поиск.

**Query-параметры**

| Параметр | Тип | Обязателен | Описание |
|---|---|---|---|
| `category` | string | Нет | `conifer`, `deciduous`, `хвойные`, `лиственные`, `all` |
| `search` | string | Нет | Поиск по названию, латинскому названию и краткому описанию |

**Пример**

```http
GET /api/trees?category=conifer&search=сосна HTTP/1.1
Host: localhost:5080
```

```powershell
curl.exe "http://localhost:5080/api/trees?category=conifer"
```

**200 OK**

```json
{
  "count": 4,
  "items": [
    {
      "id": 1,
      "slug": "sosna",
      "name": "Сосна обыкновенная",
      "latinName": "Pinus sylvestris",
      "category": "Conifer",
      "height": 3.5,
      "age": 8,
      "price": 18900,
      "stock": 12,
      "isFeatured": true,
      "image": "/images/products/pine.jpg",
      "shortDescription": "Смолистый ствол, ажурная крона и хвоя, которая пахнет летом.",
      "description": "Сосна обыкновенная — самое выносливое хвойное дерево...",
      "light": "Солнце",
      "soil": "Песчаная, дренированная",
      "crownWidth": "2–3 м",
      "categoryLabel": "Хвойное",
      "categoryCode": "conifer",
      "stockLabel": "В наличии: 12"
    }
  ]
}
```

**Ошибки**

| Код | Когда |
|---|---|
| `400 Bad Request` | `category` передан, но не распознан |

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Неизвестная категория",
  "status": 400,
  "detail": "Используйте category=conifer, category=deciduous или не передавайте параметр."
}
```

---

### GET /api/trees/{id}

**Пример**

```http
GET /api/trees/1
```

**200 OK** — объект `TreeProduct` (та же структура, что в массиве выше).

**404 Not Found**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Дерево не найдено",
  "status": 404
}
```

---

## Корзина

Корзина привязана к cookie сессии `.krona.session`. Один и тот же пользователь в разных браузерах имеет разные корзины. Корзина хранится на сервере, в JSON попадают только `treeId` и `quantity`.

### GET /api/cart

**200 OK**

```json
{
  "lines": [
    {
      "product": {
        "id": 1,
        "slug": "sosna",
        "name": "Сосна обыкновенная",
        "latinName": "Pinus sylvestris",
        "category": "Conifer",
        "height": 3.5,
        "age": 8,
        "price": 18900,
        "stock": 12,
        "isFeatured": true,
        "image": "/images/products/pine.jpg",
        "shortDescription": "Смолистый ствол, ажурная крона и хвоя, которая пахнет летом.",
        "description": "Сосна обыкновенная — самое выносливое хвойное дерево...",
        "light": "Солнце",
        "soil": "Песчаная, дренированная",
        "crownWidth": "2–3 м",
        "categoryLabel": "Хвойное",
        "categoryCode": "conifer",
        "stockLabel": "В наличии: 12"
      },
      "quantity": 2,
      "lineTotal": 37800
    }
  ],
  "itemCount": 2,
  "uniqueCount": 1,
  "subtotal": 37800,
  "isEmpty": false
}
```

`lineTotal` = `product.price × quantity`. `subtotal` = сумма всех `lineTotal`. `itemCount` — сумма количеств, `uniqueCount` — число разных пород.

---

### POST /api/cart/items

Добавляет дерево. Если дерево уже есть, количество увеличивается.

**Заголовки**

```http
Content-Type: application/json
RequestVerificationToken: <token>
```

**Тело**

```json
{
  "treeId": 1,
  "quantity": 2
}
```

| Поле | Тип | Ограничения |
|---|---|---|
| `treeId` | int | ≥ 1, должен существовать |
| `quantity` | int | 1–10, не больше остатка |

**200 OK** — обновлённая корзина (структура как у `GET /api/cart`).

**400 Bad Request**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Не удалось добавить дерево",
  "status": 400,
  "detail": "В наличии только 7 шт. этого дерева."
}
```

Возможные причины: нет дерева с таким `id`, нулевой остаток, превышен остаток, количество вне 1–10, отсутствует/просрочен CSRF-токен, неверный JSON.

---

### PATCH /api/cart/items/{treeId}

Устанавливает новое количество для уже добавленного дерева. Не добавляет отсутствующее.

**Тело**

```json
{
  "quantity": 3
}
```

**200 OK** — обновлённая корзина.

**400 Bad Request** — количество вне 1–10, превышен остаток, дерева нет в корзине.

---

### DELETE /api/cart/items/{treeId}

Убирает дерево из корзины.

**200 OK** — обновлённая корзина. Если дерева не было, вернётся `400` с пояснением.

---

### DELETE /api/cart

Полностью очищает корзину.

**204 No Content** — тело отсутствует.

**400 Bad Request** — нет CSRF-токена.

---

## Заказы

### POST /api/orders

Оформляет **текущую корзину сессии**. Если корзина пуста — `400`. После успеха корзина очищается.

**Тело**

```json
{
  "customerName": "Анна Смирнова",
  "phone": "+7 (999) 123-45-67",
  "email": "anna@example.com",
  "city": "Москва",
  "address": "ул. Лесная, 12, участок 4",
  "deliveryMethod": "CityDelivery",
  "comment": "Узкий въезд, нужна посадка под ключ.",
  "acceptTerms": true
}
```

| Поле | Обязательно | Правило |
|---|---|---|
| `customerName` | Да | 2–80 символов |
| `phone` | Да | `+`, цифры, пробелы, скобки, дефис; 10–20 символов |
| `email` | Нет | Валидный email, до 120 символов |
| `city` | Да | До 80 символов |
| `address` | Да | 5–220 символов |
| `deliveryMethod` | Нет | `Pickup`, `CityDelivery`, `Intercity`; по умолчанию `Pickup` |
| `comment` | Нет | До 600 символов |
| `acceptTerms` | Да | Должно быть `true` |

**201 Created**

Заголовок `Location: /api/orders/KR-2612-AB12CD`.

```json
{
  "number": "KR-2612-AB12CD",
  "createdAtUtc": "2026-12-06T16:00:00Z",
  "status": "Новый",
  "total": 37800,
  "deliveryMethodLabel": "Доставка по городу",
  "itemCount": 2,
  "items": [
    {
      "name": "Сосна обыкновенная",
      "latinName": "Pinus sylvestris",
      "unitPrice": 18900,
      "quantity": 2,
      "lineTotal": 37800
    }
  ]
}
```

**400 Bad Request** — ошибки валидации в формате `ValidationProblemDetails`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "AcceptTerms": ["Нужно подтвердить согласие на обработку данных"],
    "Phone": ["Телефон может содержать цифры, пробелы, скобки, дефис и +"]
  }
}
```

---

### GET /api/orders/{number}

Возвращает безопасную выжимку заказа: без имени, телефона, email и адреса. Номер чувствителен к регистру? Нет — сравнение `OrdinalIgnoreCase`, но формат всегда верхний.

**200 OK** — объект `OrderSummaryResponse`.

**404 Not Found** — заказа с таким номером нет.

---

## Ошибки

Все ошибки API — `application/problem+json` (`ProblemDetails`):

| Поле | Значение |
|---|---|
| `type` | Ссылка на раздел RFC 9110 |
| `title` | Короткое название ошибки |
| `status` | HTTP-код |
| `detail` | Понятное описание (там, где есть) |
| `errors` | Только для ошибок валидации |

Типичные коды:

| Код | Причина |
|---|---|
| `400` | Неверные данные, остаток, CSRF, пустая корзина |
| `404` | Нет дерева или заказа |
| `415` | Неверный `Content-Type` (нужен `application/json`) |
| `500` | Внутренняя ошибка (в Development — страница с исключением) |

---

## Ограничения

- Не больше **10** деревьев одного вида в одной корзине.
- Количество не может превышать `stock`.
- Цена всегда берётся из сервера; поля цены в запросе игнорируются (их нет в контракте).
- Заказы хранятся в JSON-файле, а не в БД. Для реального магазина нужна транзакционная база.
- Сессии хранятся в памяти процесса: после перезапуска приложения корзины сбрасываются. Заказы в `Data/orders.json` сохраняются.

---

## Полный сценарий

```powershell
$base = "http://localhost:5080"
$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession

# 1. Токен и cookie
$html = (Invoke-WebRequest "$base/" -WebSession $session -UseBasicParsing).Content
$token = [regex]::Match($html, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"').Groups[1].Value

# 2. Каталог
Invoke-RestMethod "$base/api/trees?category=conifer" | ConvertTo-Json -Depth 4

# 3. Добавить сосну
$headers = @{ RequestVerificationToken = $token }
Invoke-RestMethod "$base/api/cart/items" -Method Post -WebSession $session `
  -Headers $headers -ContentType "application/json" `
  -Body '{"treeId":1,"quantity":1}' | ConvertTo-Json -Depth 4

# 4. Оформить заказ
$order = Invoke-RestMethod "$base/api/orders" -Method Post -WebSession $session `
  -Headers $headers -ContentType "application/json" `
  -Body (@{
      customerName = "Анна Смирнова"
      phone = "+7 (999) 123-45-67"
      email = "anna@example.com"
      city = "Москва"
      address = "ул. Лесная, 12"
      deliveryMethod = "CityDelivery"
      comment = "Нужна посадка"
      acceptTerms = $true
  } | ConvertTo-Json)

$order.number
Invoke-RestMethod "$base/api/orders/$($order.number)" | ConvertTo-Json -Depth 4
```

> **Важно для PowerShell 5.1:** `WebRequestSession` запоминает заголовки предыдущего запроса, поэтому при проверке CSRF используйте новую сессию. В браузере и `curl` такого поведения нет.
