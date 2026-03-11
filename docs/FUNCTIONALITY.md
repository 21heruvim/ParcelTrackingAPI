# Функциональность ParcelTrackingAPI

## Аутентификация

Большинство эндпоинтов требуют заголовок:
```
X-Api-Key: dev-api-key-12345
```

Аутентификация реализована через `ApiKeyAuthenticationHandler`. Контроллеры помечены `[Authorize]` или `[AllowAnonymous]`. Публичный эндпоинт трекинга (`/api/tracking/{trackingNumber}`) не требует ключа.

При отсутствии или неверном ключе:
```json
HTTP 401 Unauthorized
{
  "type": "https://tools.ietf.org/html/rfc7235#section-3.1",
  "title": "Unauthorized",
  "status": 401,
  "detail": "API key is missing or invalid."
}
```

---

## 1. Адреса (Addresses)

Адрес — базовая сущность. Каждая посылка ссылается на два адреса: отправитель и получатель.

### GET /api/v1/addresses
Возвращает все адреса.

**Ответ:**
```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "street1": "123 Main St",
    "street2": "Suite 100",
    "city": "New York",
    "state": "NY",
    "postalCode": "10001",
    "countryCode": "US",
    "isResidential": false,
    "contactName": "John Smith",
    "companyName": "Acme Corp",
    "phone": "+12125551234",
    "email": "john@acme.com",
    "createdAt": "2026-01-15T10:30:00Z",
    "updatedAt": "2026-01-15T10:30:00Z"
  }
]
```

### GET /api/v1/addresses/{id}
Возвращает один адрес. `404` если не найден.

### POST /api/v1/addresses
Создаёт новый адрес.

**Тело запроса:**
```json
{
  "street1": "456 Oak Avenue",
  "street2": null,
  "city": "Los Angeles",
  "state": "CA",
  "postalCode": "90001",
  "countryCode": "US",
  "isResidential": true,
  "contactName": "Jane Doe",
  "companyName": null,
  "phone": "+13105559876",
  "email": "jane@example.com"
}
```

**Ответ:** `201 Created` + созданный адрес

### PUT /api/v1/addresses/{id}
Полное обновление адреса. Те же правила валидации что и при создании.

### DELETE /api/v1/addresses/{id}
Удаление адреса. `404` если не найден. `204 No Content` при успехе.

> Нельзя удалить адрес у которого есть связанные посылки — БД вернёт ошибку (ограничение `OnDelete: Restrict`).

---

## 2. Регистрация посылки

### POST /api/v1/parcels

**Тело запроса:**
```json
{
  "shipperAddressId": "uuid отправителя",
  "recipientAddressId": "uuid получателя",
  "serviceType": "Express",
  "weight": 2.5,
  "weightUnit": "Kg",
  "length": 30,
  "width": 20,
  "height": 15,
  "dimensionUnit": "Cm",
  "description": "Electronics",
  "declaredValue": 500.00,
  "currency": "USD",
  "contentItems": [
    {
      "hsCode": "8471.30",
      "description": "Laptop computer",
      "quantity": 1,
      "unitValue": 500.00,
      "currency": "USD",
      "weight": 2.5,
      "weightUnit": "Kg",
      "countryOfOrigin": "CN"
    }
  ]
}
```

**Допустимые значения:**
- `serviceType`: `Economy`, `Standard`, `Express`, `Overnight`
- `weightUnit`: `Lb`, `Kg`
- `dimensionUnit`: `In`, `Cm`

**Валидация:**
- `shipperAddressId` и `recipientAddressId` не должны совпадать
- Оба адреса должны существовать в БД
- Вес и габариты: больше 0
- DeclaredValue: больше 0 если указан

**Что происходит внутри:**
1. Генерируется уникальный TrackingNumber формата `PKT` + 12 символов (A-Z0-9), например `PKT7G4KM2XB9NQ1`
2. Статус устанавливается `LabelCreated`
3. Рассчитывается предварительная дата доставки (EDD)
4. Автоматически создаётся первый TrackingEvent типа `LabelCreated`
5. Всё сохраняется в БД атомарно

**Ответ:** `201 Created` + ParcelDto

---

## 3. Получение посылок

### GET /api/v1/parcels
Список посылок с фильтрацией и курсорной пагинацией.

**Query параметры:**

| Параметр | Тип | Описание |
|---|---|---|
| `status` | string | Фильтр по статусу (`LabelCreated`, `PickedUp`, `InTransit`, `OutForDelivery`, `Delivered`, `Exception`, `Returned`) |
| `serviceType` | string | Фильтр по типу сервиса |
| `createdFrom` | datetime | Посылки созданные после этой даты |
| `createdTo` | datetime | Посылки созданные до этой даты |
| `search` | string | Поиск по tracking number |
| `sortBy` | string | Поле сортировки |
| `sortDir` | string | `desc` (default), `asc` |
| `cursor` | string | Токен для следующей страницы (base64) |
| `limit` | int | Размер страницы, 1-100 (default: 20) |

**Ответ (PagedResult):**
```json
{
  "items": [ ... ],
  "totalCount": 200,
  "nextCursor": "MjAyNi0wMS0xNVQxMDozMDowMFo=",
  "hasNextPage": true
}
```

Курсорная пагинация эффективнее offset-пагинации при больших объёмах данных.

### GET /api/v1/parcels/exceptions
Все посылки с активным статусом `Exception`.

**Ответ:** `200 OK` + массив ParcelDto

### GET /api/v1/parcels/{id}
Посылка по ID. Включает полные данные об отправителе, получателе и содержимом.

---

## 4. Публичный трекинг

### GET /api/tracking/{trackingNumber}

**Публичный** endpoint — не требует `X-Api-Key`. Работает как на сайтах FedEx/UPS.

```
GET /api/tracking/PKT7G4KM2XB9NQ1
```

**Ответ:**
```json
{
  "trackingNumber": "PKT7G4KM2XB9NQ1",
  "status": "InTransit",
  "recipientCity": "Los Angeles",
  "recipientState": "CA",
  "shippedAt": "2026-03-10T08:00:00Z",
  "deliveredAt": null,
  "daysInTransit": 1,
  "isDelivered": false
}
```

`404` если посылка с таким номером не существует.

---

## 5. Жизненный цикл статусов (State Machine)

### PATCH /api/v1/parcels/{id}

Единственный способ изменить статус посылки. Использует **JSON Patch** (`application/json-patch+json`). State machine гарантирует что невозможные переходы отклоняются.

**Заголовок:** `Content-Type: application/json-patch+json`

**Тело запроса (JSON Patch):**
```json
[
  { "op": "replace", "path": "/status", "value": "PickedUp" }
]
```

**Допустимые переходы:**

```
LabelCreated   → PickedUp | Exception
PickedUp       → InTransit | Exception
InTransit      → OutForDelivery | Exception
OutForDelivery → Delivered | Exception
Exception      → Returned
Delivered      → (терминальный)
Returned       → (терминальный)
```

**При успешном переходе:**
- Статус посылки обновляется
- Автоматически создаётся TrackingEvent

**При недопустимом переходе:**
```json
HTTP 422 Unprocessable Entity
{
  "title": "Invalid Status Transition",
  "status": 422,
  "detail": "Invalid status transition from 'Delivered' to 'InTransit'."
}
```

**При попытке изменить терминальный статус:**
```json
HTTP 422 Unprocessable Entity
{
  "title": "Terminal Status",
  "status": 422,
  "detail": "Parcel is in terminal status 'Delivered' and cannot be modified."
}
```

---

## 6. История отслеживания (Tracking Events)

### GET /api/v1/parcels/{id}/events
Полная история событий по посылке с фильтрацией.

**Query параметры:**

| Параметр | Описание |
|---|---|
| `eventType` | Фильтр по типу события |
| `location` | Поиск по локации (частичное совпадение) |
| `from` | События после этой даты |
| `to` | События до этой даты |
| `sortDir` | `desc` (default) — новые первые, `asc` — хронологически |

**Пример ответа:**
```json
[
  {
    "id": "...",
    "parcelId": "...",
    "eventType": "OutForDelivery",
    "timestamp": "2026-03-11T08:00:00Z",
    "description": "Parcel is out for delivery.",
    "locationCity": "Los Angeles",
    "locationState": "CA",
    "locationCountry": "US",
    "delayReason": null
  }
]
```

### POST /api/v1/parcels/{id}/events
Добавление события вручную (например, оператором). **Не меняет статус посылки** — только фиксирует факт.

**Тело запроса:**
```json
{
  "eventType": "ArrivedAtFacility",
  "timestamp": "2026-03-11T12:00:00Z",
  "description": "Package arrived at Chicago hub.",
  "locationCity": "Chicago",
  "locationState": "IL",
  "locationCountry": "US"
}
```

**Ответ:** `201 Created` + TrackingEventDto

---

## 7. Подтверждение доставки (Proof of Delivery)

### POST /api/v1/parcels/{trackingNumber}/delivery-confirmation
Фиксирует факт доставки.

**Тело запроса:**
```json
{
  "receivedBy": "John Smith",
  "deliveryLocation": "Front door",
  "signatureImage": "base64-encoded-signature-or-null",
  "deliveredAt": "2026-03-11T14:35:00Z"
}
```

**Что происходит:**
1. Проверяется что посылка в статусе `OutForDelivery` (иначе `409 Conflict`)
2. Создаётся запись `DeliveryConfirmation`
3. Статус посылки → `Delivered` (терминальный)
4. Фиксируется `ActualDeliveryDate`

**Ответ:** `201 Created` + DeliveryConfirmationDto

```json
{
  "id": "...",
  "parcelId": "...",
  "trackingNumber": "PKT7G4KM2XB9NQ1",
  "receivedBy": "John Smith",
  "deliveryLocation": "Front door",
  "hasSignature": true,
  "signatureImage": "base64...",
  "deliveredAt": "2026-03-11T14:35:00Z",
  "createdAt": "2026-03-11T14:35:02Z",
  "isOnTime": true
}
```

### GET /api/v1/parcels/{trackingNumber}/delivery-confirmation
Получить подтверждение доставки (PoD). `404` если посылка ещё не доставлена.

---

## 8. Исключения и повторная доставка

### POST /api/v1/parcels/{id}/exception
Сообщить о проблеме при доставке. Переводит посылку в статус `Exception`.

**Тело запроса:**
```json
{
  "reason": "RecipientUnavailable",
  "description": "No one answered the door."
}
```

**Допустимые значения `reason`:** `AddressNotFound`, `RecipientUnavailable`, `DamagedInTransit`, `WeatherDelay`, `CustomsHold`, `RefusedByRecipient`

**Ответ:** `200 OK` + обновлённый ParcelDto

### POST /api/v1/parcels/{id}/retry
Повторная попытка доставки. Доступно только из статуса `Exception`.

**Тело запроса:**
```json
{
  "newEstimatedDeliveryDate": "2026-03-13T10:00:00Z"
}
```

**Что происходит:**
- Счётчик `DeliveryAttempts` увеличивается
- Статус возвращается в `InTransit`
- Обновляется `EstimatedDeliveryDate`

**Ответ:** `200 OK` + обновлённый ParcelDto

---

## 9. Расчёт даты доставки (EDD)

### GET /api/v1/parcels/{id}/delivery-estimate
Возвращает расчётное окно доставки.

**Алгоритм расчёта:**

| Фактор | Окно |
|---|---|
| ServiceType: Economy | 5–7 рабочих дней |
| ServiceType: Standard | 3–5 рабочих дней |
| ServiceType: Express | 1–2 рабочих дня |
| ServiceType: Overnight | 1 рабочий день |
| Международная отправка | +3–5 дней |

**Уровень уверенности (Confidence):**
- `High` — статус `OutForDelivery` или `Delivered`
- `Medium` — статус `InTransit`
- `Low` — все остальные статусы

**Ответ:**
```json
{
  "parcelId": "...",
  "earliestDelivery": "2026-03-12",
  "latestDelivery": "2026-03-13",
  "confidence": "Medium",
  "serviceType": "Express",
  "isInternational": false
}
```

### PUT /api/v1/parcels/{id}/delivery-estimate/recalculate
Принудительный пересчёт EDD на основе текущего состояния посылки. Полезно после retry или смены статуса.

**Ответ:** `200 OK` + обновлённый EstimatedDeliveryDto

---

## 10. Аналитика

Все аналитические эндпоинты требуют `X-Api-Key`. Большинство кэшируются (in-memory, 5-10 минут).

### GET /api/v1/analytics/delivery-stats
Сводная статистика за период. Query параметры: `from`, `to` (datetime).

```json
{
  "totalParcels": 200,
  "delivered": 120,
  "inTransit": 45,
  "exceptions": 12,
  "averageDeliveryTimeHours": 48.5,
  "onTimePercentage": 87.3
}
```

### GET /api/v1/analytics/daily
Статистика по дням. По умолчанию — последние 30 дней. Максимальный диапазон — 365 дней.

Query параметры: `from`, `to` (datetime).

```json
[
  {
    "date": "2026-03-11",
    "registered": 8,
    "delivered": 12,
    "exceptions": 2
  }
]
```

### GET /api/v1/analytics/performance
Детальные метрики производительности.

```json
{
  "deliverySuccessRate": 87.3,
  "averageDeliveryTimeHours": 48.5,
  "totalDelivered": 120,
  "totalReturned": 8
}
```

### GET /api/v1/analytics/exception-reasons
Топ причин исключений с количеством.

```json
[
  { "reason": "RecipientUnavailable", "count": 7 },
  { "reason": "AddressNotFound", "count": 3 },
  { "reason": "WeatherDelay", "count": 2 }
]
```

### GET /api/v1/analytics/service-breakdown
Количество посылок и среднее время доставки по типу сервиса.

```json
[
  { "serviceType": "Express", "count": 80, "averageDeliveryHours": 42.3 },
  { "serviceType": "Standard", "count": 70, "averageDeliveryHours": 98.5 }
]
```

### GET /api/v1/analytics/pipeline
Снимок текущего распределения посылок по статусам (real-time, кэш 1 мин).

```json
{
  "LabelCreated": 15,
  "PickedUp": 10,
  "InTransit": 45,
  "OutForDelivery": 8,
  "Delivered": 120,
  "Exception": 12,
  "Returned": 8
}
```

---

## 11. Системные эндпоинты

### GET /health
Общая проверка здоровья. **Не требует API Key.**

```json
{
  "status": "Healthy",
  "checks": [
    {
      "name": "postgresql",
      "status": "Healthy",
      "description": null,
      "duration": 12.5
    }
  ]
}
```

Если БД недоступна — статус `Unhealthy`, HTTP код `503`.

### GET /health/live
Liveness probe — проверяет только что процесс запущен. Не проверяет БД.

### GET /health/ready
Readiness probe — проверяет готовность к приёму трафика (включает проверку БД).

### GET /scalar/v1
Scalar UI — интерактивная документация API. Доступна только в Development окружении. Поддерживает авторизацию через `X-Api-Key`.

### GET /openapi/v1.json
OpenAPI JSON schema. Доступна только в Development окружении.

---

## Обработка ошибок

Все ошибки возвращаются в формате **Problem Details (RFC 7807)**:

```json
{
  "type": "https://httpstatuses.com/404",
  "title": "Not Found",
  "status": 404,
  "detail": "Parcel with ID 'abc-123' was not found.",
  "instance": "/api/v1/parcels/abc-123"
}
```

### Таблица HTTP кодов

| Код | Ситуация |
|---|---|
| `200 OK` | Успешный GET, PATCH, операции (exception, retry, PoD GET) |
| `201 Created` | Успешное создание (POST address, POST parcel, POST event, POST delivery-confirmation) |
| `204 No Content` | Успешное удаление |
| `400 Bad Request` | Ошибка валидации, неверные параметры |
| `401 Unauthorized` | Отсутствует или неверный API key |
| `404 Not Found` | Ресурс не найден |
| `409 Conflict` | Конфликт состояния (например, PoD уже существует) |
| `422 Unprocessable Entity` | Недопустимый переход статуса, терминальный статус |
| `429 Too Many Requests` | Превышен rate limit (100 req/min) |
| `500 Internal Server Error` | Необработанная ошибка сервера |

---

## Rate Limiting

Ограничение: **100 запросов в минуту** на IP (фиксированное окно). При превышении:

```
HTTP 429 Too Many Requests
X-RateLimit-Limit: 100
X-RateLimit-Reset: <unix timestamp>
```

---

## Тестовые данные (Bogus Seed)

При первом запуске автоматически генерируются:

- **50 адресов** в нескольких странах
- **200 посылок** с реалистичным распределением статусов
- **Полные цепочки TrackingEvents** для каждой посылки
- **DeliveryConfirmation** для всех посылок со статусом `Delivered`
- **30 watchers** (подписчиков на посылки)

Seed выполняется только один раз — если в таблице `Parcels` уже есть данные, сидер пропускает выполнение.

---

## Быстрый старт

### 1. Требования
- .NET 10 SDK
- PostgreSQL (запущен на localhost:5432)

### 2. Создать базу данных
```sql
CREATE DATABASE parceltracking_dev;
```

### 3. Запустить
```bash
dotnet run --project src/ParcelTrackingAPI.API
```

### 4. Проверить
- Scalar UI: `http://localhost:5010/scalar/v1`
- Health: `http://localhost:5010/health`
- API Key: `dev-api-key-12345`

При первом запуске автоматически применятся миграции и загрузятся тестовые данные.

### 5. Пример запроса
```bash
# Получить список посылок
curl -H "X-Api-Key: dev-api-key-12345" http://localhost:5010/api/v1/parcels

# Публичный трекинг (без ключа)
curl http://localhost:5010/api/tracking/PKT7G4KM2XB9NQ1
```
