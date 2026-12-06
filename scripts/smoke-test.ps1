# =============================================================================
#  smoke-test.ps1 — сквозная проверка API и сценария покупки.
#
#  Запуск (приложение уже должно работать):
#      powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test.ps1
#      powershell -ExecutionPolicy Bypass -File .\scripts\smoke-test.ps1 -BaseUrl http://localhost:5080
#
#  Скрипт использует одну WebSession: cookie сессии и anti-forgery-cookie
#  сохраняются между запросами, поэтому корзина «переживает» вызовы API.
# =============================================================================

param(
    [string]$BaseUrl = "http://localhost:5080"
)

$ErrorActionPreference = "Stop"
$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$script:passed = 0
$script:failed = 0

function Assert-True {
    param([bool]$Condition, [string]$Name)
    if ($Condition) {
        Write-Host "  [OK]   $Name" -ForegroundColor Green
        $script:passed++
    }
    else {
        Write-Host "  [FAIL] $Name" -ForegroundColor Red
        $script:failed++
    }
}

function Get-CsrfToken {
    $page = Invoke-WebRequest -Uri "$BaseUrl/" -WebSession $session -UseBasicParsing
    $match = [regex]::Match($page.Content, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    if (-not $match.Success) { throw "Не найден anti-forgery-токен на главной странице." }
    return $match.Groups[1].Value
}

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Path,
        $Body,
        [string]$Token
    )

    $headers = @{}
    if ($Token) { $headers["RequestVerificationToken"] = $Token }

    $parameters = @{
        Uri         = "$BaseUrl$Path"
        Method      = $Method
        WebSession  = $session
        Headers     = $headers
        ContentType = "application/json"
        UseBasicParsing = $true
    }
    if ($null -ne $Body) {
        $parameters["Body"] = ($Body | ConvertTo-Json -Depth 8)
    }

    return Invoke-WebRequest @parameters
}

Write-Host "`n== Проверка страниц ==" -ForegroundColor Cyan
foreach ($page in @("/", "/catalog", "/catalog?category=conifer", "/cart")) {
    $response = Invoke-WebRequest -Uri "$BaseUrl$page" -WebSession $session -UseBasicParsing
    Assert-True ($response.StatusCode -eq 200 -and $response.Content.Length -gt 1000) "GET $page"
}

Write-Host "`n== Проверка каталога API ==" -ForegroundColor Cyan
$all = Invoke-Api -Method Get -Path "/api/trees"
$allJson = $all.Content | ConvertFrom-Json
Assert-True ($allJson.count -eq 6) "GET /api/trees возвращает 6 деревьев"

$conifers = (Invoke-Api -Method Get -Path "/api/trees?category=conifer").Content | ConvertFrom-Json
Assert-True ($conifers.count -eq 4) "Фильтр category=conifer возвращает 4 дерева"

$search = (Invoke-Api -Method Get -Path ("/api/trees?search=" + [uri]::EscapeDataString("берёза"))).Content | ConvertFrom-Json
Assert-True ($search.count -eq 1) "Поиск по слову «берёза» возвращает 1 дерево"

try {
    Invoke-Api -Method Get -Path "/api/trees?category=unknown" | Out-Null
    Assert-True $false "Неизвестная категория должна возвращать 400"
}
catch {
    Assert-True ($_.Exception.Response.StatusCode.value__ -eq 400) "Неизвестная категория возвращает 400"
}

try {
    Invoke-Api -Method Get -Path "/api/trees/999" | Out-Null
    Assert-True $false "Несуществующее дерево должно возвращать 404"
}
catch {
    Assert-True ($_.Exception.Response.StatusCode.value__ -eq 404) "Несуществующее дерево возвращает 404"
}

Write-Host "`n== Проверка корзины ==" -ForegroundColor Cyan
$token = Get-CsrfToken
$cart = (Invoke-Api -Method Post -Path "/api/cart/items" -Token $token -Body @{ treeId = 1; quantity = 1 }).Content | ConvertFrom-Json
Assert-True ($cart.itemCount -eq 1) "Добавление сосны: в корзине 1 дерево"

$cart = (Invoke-Api -Method Post -Path "/api/cart/items" -Token $token -Body @{ treeId = 1; quantity = 1 }).Content | ConvertFrom-Json
Assert-True ($cart.itemCount -eq 2) "Повторное добавление увеличивает количество до 2"

$cart = (Invoke-Api -Method Patch -Path "/api/cart/items/1" -Token $token -Body @{ quantity = 3 }).Content | ConvertFrom-Json
Assert-True ($cart.itemCount -eq 3) "PATCH меняет количество на 3"

# Важно: WebRequestSession запоминает заголовки предыдущего запроса, поэтому
# для проверки CSRF берём свежую сессию и не передаём заголовок вообще.
$csrflessSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Invoke-WebRequest -Uri "$BaseUrl/" -WebSession $csrflessSession -UseBasicParsing | Out-Null
try {
    Invoke-WebRequest -Uri "$BaseUrl/api/cart/items" `
        -Method Post `
        -WebSession $csrflessSession `
        -ContentType "application/json" `
        -Body (@{ treeId = 1; quantity = 1 } | ConvertTo-Json) `
        -UseBasicParsing | Out-Null
    Assert-True $false "POST без anti-forgery-токена должен возвращать 400"
}
catch {
    Assert-True ($_.Exception.Response.StatusCode.value__ -eq 400) "POST без anti-forgery-токена возвращает 400"
}

$cart = (Invoke-Api -Method Delete -Path "/api/cart/items/1" -Token $token).Content | ConvertFrom-Json
Assert-True ($cart.itemCount -eq 0) "DELETE убирает дерево из корзины"

Write-Host "`n== Оформление заказа через API ==" -ForegroundColor Cyan
Invoke-Api -Method Post -Path "/api/cart/items" -Token $token -Body @{ treeId = 2; quantity = 2 } | Out-Null

$orderResponse = Invoke-Api -Method Post -Path "/api/orders" -Token $token -Body @{
    customerName     = "Тестовый Покупатель"
    phone            = "+7 (999) 000-11-22"
    email            = "test@example.com"
    city             = "Москва"
    address          = "ул. Тестовая, 1"
    deliveryMethod   = "CityDelivery"
    comment          = "Проверка smoke-test"
    acceptTerms      = $true
}
$order = $orderResponse.Content | ConvertFrom-Json
Assert-True ($orderResponse.StatusCode -eq 201) "POST /api/orders возвращает 201 Created"
Assert-True ($order.number -match '^KR-\d{4}-[0-9A-F]{6}$') "Номер заказа имеет формат KR-YYMM-XXXXXX"
Assert-True ($order.total -eq 49000) "Итог заказа посчитан сервером: 2 × 24 500 = 49 000 ₽"
Assert-True ($order.itemCount -eq 2) "В заказе 2 единицы"

$saved = (Invoke-Api -Method Get -Path "/api/orders/$($order.number)").Content | ConvertFrom-Json
Assert-True ($saved.number -eq $order.number) "GET /api/orders/{number} находит заказ"

$emptyCart = (Invoke-Api -Method Get -Path "/api/cart").Content | ConvertFrom-Json
Assert-True ($emptyCart.itemCount -eq 0) "После оформления корзина очищена"

$orderFile = Join-Path $PSScriptRoot "..\Data\orders.json"
Assert-True (Test-Path $orderFile) "Файл Data/orders.json создан"

Write-Host "`n=============================================" -ForegroundColor Cyan
Write-Host "Пройдено: $script:passed" -ForegroundColor Green
Write-Host "Провалено: $script:failed" -ForegroundColor $(if ($script:failed -eq 0) { "Green" } else { "Red" })
Write-Host "=============================================" -ForegroundColor Cyan

if ($script:failed -gt 0) { exit 1 }
