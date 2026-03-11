# Архитектура ParcelTrackingAPI

## Общая концепция

Проект построен по принципу **Clean Architecture** (Чистая Архитектура). Главная идея — зависимости направлены только внутрь: внешние слои знают о внутренних, но не наоборот. Это позволяет менять БД, фреймворк или транспорт не затрагивая бизнес-логику.

```
┌─────────────────────────────────────────┐
│              API (внешний)              │  HTTP, Controllers, Middleware, Auth
├─────────────────────────────────────────┤
│          Infrastructure                 │  БД, EF Core, Seed, Migrations
├─────────────────────────────────────────┤
│           Application                   │  Сервисы, DTOs, Валидация, StateMachine
├─────────────────────────────────────────┤
│             Domain (ядро)               │  Сущности, Энамы, Исключения
└─────────────────────────────────────────┘
         Зависимости идут снизу вверх →
```

---

## Слои и проекты

### 1. ParcelTrackingAPI.Domain

**Ядро системы. Не зависит ни от чего.**

Содержит только чистые C# классы без каких-либо фреймворков.

#### Entities (Сущности)

```
Domain/Entities/
├── Address.cs
├── Parcel.cs
├── TrackingEvent.cs
├── DeliveryConfirmation.cs
├── ParcelContentItem.cs
└── ParcelWatcher.cs
```

| Файл | Назначение |
|---|---|
| `Address.cs` | Адрес (отправитель / получатель). Поля: Street1, Street2, City, State, PostalCode, CountryCode, IsResidential, ContactName, CompanyName, Phone, Email. Связан с посылками через `ShippedParcels` и `ReceivedParcels`. |
| `Parcel.cs` | Главная сущность — посылка. Содержит TrackingNumber, Status, ServiceType, Weight/WeightUnit, Length/Width/Height/DimensionUnit, ShipperAddressId/RecipientAddressId, Currency, DeclaredValue, DeliveryAttempts, EstimatedDeliveryDate, ActualDeliveryDate, ContentItems, Watchers. |
| `TrackingEvent.cs` | Одна запись в истории отслеживания. Фиксирует: EventType, Timestamp, Description, LocationCity/State/Country, DelayReason. |
| `DeliveryConfirmation.cs` | Подтверждение факта доставки (Proof of Delivery). Содержит ReceivedBy, SignatureImage (base64), DeliveryLocation, DeliveredAt. |
| `ParcelContentItem.cs` | Позиция содержимого посылки (для таможни): HsCode (XXXX.XX), Description, Quantity, UnitValue, Currency, Weight, WeightUnit, CountryOfOrigin. |
| `ParcelWatcher.cs` | Подписчик на уведомления по посылке. Поля: Email, Name, CreatedAt. Связь many-to-many с Parcel. |

#### Enums (Перечисления)

```
Domain/Enums/
├── ParcelStatus.cs
├── ServiceType.cs
├── EventType.cs
├── ExceptionReason.cs
├── WeightUnit.cs
└── DimensionUnit.cs
```

| Файл | Значения |
|---|---|
| `ParcelStatus.cs` | LabelCreated=0, PickedUp=1, InTransit=2, OutForDelivery=3, Delivered=4, Exception=5, Returned=6 |
| `ServiceType.cs` | Economy=0, Standard=1, Express=2, Overnight=3 |
| `EventType.cs` | LabelCreated, PickedUp, ArrivedAtFacility, DepartedFacility, InTransit, OutForDelivery, Delivered, DeliveryAttempted, Exception, Returned, AddressCorrection, CustomsClearance, HeldAtFacility |
| `ExceptionReason.cs` | AddressNotFound=0, RecipientUnavailable=1, DamagedInTransit=2, WeatherDelay=3, CustomsHold=4, RefusedByRecipient=5 |
| `WeightUnit.cs` | Lb=0, Kg=1 |
| `DimensionUnit.cs` | In=0, Cm=1 |

#### Exceptions (Доменные исключения)

```
Domain/Exceptions/
├── DomainException.cs
├── InvalidStatusTransitionException.cs
└── TerminalStatusException.cs
```

| Файл | Когда бросается |
|---|---|
| `DomainException.cs` | Базовый класс для всех доменных ошибок. |
| `InvalidStatusTransitionException.cs` | Попытка перевести посылку в недопустимый статус (например, из `Delivered` в `InTransit`). |
| `TerminalStatusException.cs` | Попытка изменить посылку в терминальном статусе (`Delivered` или `Returned`). |

---

### 2. ParcelTrackingAPI.Application

**Бизнес-логика и оркестрация. Зависит только от Domain.**

Здесь находится весь "мозг" приложения: сервисы, правила валидации, state machine, DTO.

#### Interfaces

```
Application/Interfaces/
└── IApplicationDbContext.cs
```

`IApplicationDbContext` — интерфейс для работы с БД. Определяет `DbSet<T>` для всех сущностей и метод `SaveChangesAsync`. Сервисы работают через этот интерфейс, не зная о конкретной реализации (PostgreSQL, SQLite и т.д.).

Это ключевой принцип — **инверсия зависимостей**: Application диктует контракт, Infrastructure его реализует.

#### StateMachine

```
Application/StateMachine/
└── ParcelStateMachine.cs
```

Реализует конечный автомат (Finite State Machine) для управления жизненным циклом посылки.

Хранит словарь `AllowedTransitions` — для каждого статуса список допустимых переходов:

```
LabelCreated    → [PickedUp, Exception]
PickedUp        → [InTransit, Exception]
InTransit       → [OutForDelivery, Exception]
OutForDelivery  → [Delivered, Exception]
Exception       → [Returned]
Delivered       → []  (терминальный)
Returned        → []  (терминальный)
```

Методы:
- `ValidateTransition(from, to)` — бросает исключение если переход недопустим
- `IsTerminal(status)` — возвращает true для финальных статусов
- `GetAllowedTransitions(from)` — список куда можно перейти

#### Services (Сервисы)

```
Application/Services/
├── IAddressService.cs / AddressService.cs
├── ParcelService.cs
├── TrackingEventService.cs
├── DeliveryService.cs
├── IAnalyticsService.cs / AnalyticsService.cs
├── IDeliveryEstimationService.cs / EstimatedDeliveryService.cs
└── TrackingNumberGenerator.cs
```

| Файл | Ответственность |
|---|---|
| `AddressService.cs` | CRUD для адресов. Маппинг Address → AddressDto. Метод `ExistsAsync` для FK-валидации при регистрации посылки. |
| `ParcelService.cs` | Регистрация посылок, получение (по ID, по TrackingNumber, список с пагинацией и фильтрами), обновление статуса через state machine, получение посылок с активными исключениями. |
| `TrackingEventService.cs` | Получение истории событий с фильтрацией (по типу, локации, датам), добавление события вручную. |
| `DeliveryService.cs` | Подтверждение доставки (PoD), получение PoD, репортинг исключений, повторная доставка (retry), расчёт и пересчёт EDD. |
| `AnalyticsService.cs` | Агрегированная статистика: summary, daily breakdown, performance, exception reasons, service breakdown, pipeline snapshot. |
| `EstimatedDeliveryService.cs` | Расчёт даты доставки (EDD) на основе типа сервиса, признака международности, и истории попыток. |
| `TrackingNumberGenerator.cs` | Генерация уникального номера формата `PKT` + 12 случайных символов (A-Z0-9), например `PKT7G4KM2XB9NQ1`. Использует `Random.Shared`. Проверяет коллизии и повторяет генерацию при дубликате. |

#### DTOs (Data Transfer Objects)

```
Application/DTOs/
├── Addresses/   CreateAddressRequest, UpdateAddressRequest, AddressDto
├── Parcels/     RegisterParcelRequest, RegisterParcelContentItemRequest,
│                ParcelDto, ParcelContentItemDto, ParcelQueryParams,
│                UpdateParcelStatusRequest
├── TrackingEvents/ CreateTrackingEventRequest, TrackingEventDto, TrackingEventQueryParams
├── Delivery/    ConfirmDeliveryRequest, DeliveryConfirmationDto,
│                ReportExceptionRequest, RetryDeliveryRequest, EstimatedDeliveryDto
├── Analytics/   AnalyticsSummaryDto, DailyAnalyticsDto, PerformanceAnalyticsDto,
│                ExceptionReasonSummaryDto, ServiceBreakdownDto
├── Tracking/    TrackingResponseDto
└── Common/      PagedResult<T>
```

DTO — это "контракт API". Клиент видит только DTO, никогда не видит доменные сущности напрямую.

**Request DTOs** — то что приходит от клиента (входные данные).
**Response DTOs** — то что уходит клиенту (выходные данные).
**QueryParams** — параметры фильтрации/сортировки из URL query string.

#### Validators

```
Application/Validators/
├── IAddressFields.cs              (интерфейс для shared-правил)
├── AddressValidatorBase.cs        (базовый валидатор адресных полей)
├── CreateAddressValidator.cs
├── UpdateAddressValidator.cs
├── RegisterParcelValidator.cs
├── UpdateParcelStatusValidator.cs
├── ConfirmDeliveryValidator.cs
├── ReportExceptionValidator.cs
├── RetryDeliveryValidator.cs
└── CreateTrackingEventValidator.cs
```

Каждый validator унаследован от `AbstractValidator<T>` (FluentValidation). Описывает правила для конкретного request DTO. Адресные validators используют общий `AddressValidatorBase` через интерфейс `IAddressFields` для избежания дублирования правил.

---

### 3. ParcelTrackingAPI.Infrastructure

**Техническая реализация. Зависит от Domain и Application.**

Знает о конкретной БД, EF Core, внешних библиотеках.

#### AppDbContext

```
Infrastructure/Data/
└── AppDbContext.cs
```

Наследует `DbContext` (EF Core) и реализует `IApplicationDbContext`. Регистрирует все `DbSet<T>` и применяет конфигурации через `ApplyConfiguration`.

#### Configurations (Конфигурации EF Core)

```
Infrastructure/Data/Configurations/
├── AddressConfiguration.cs
├── ParcelConfiguration.cs
├── TrackingEventConfiguration.cs
├── DeliveryConfirmationConfiguration.cs
├── ParcelContentItemConfiguration.cs
└── ParcelWatcherConfiguration.cs
```

Каждый файл реализует `IEntityTypeConfiguration<T>` — Fluent API для настройки маппинга сущности на таблицу:
- Первичные ключи
- Обязательные поля и максимальные длины (→ ограничения в БД)
- Точность decimal (`.HasPrecision`)
- Индексы для быстрых запросов (по `Status`, `CreatedAt`, `TrackingNumber`)
- Уникальные индексы (TrackingNumber)
- Связи между таблицами и поведение при удалении (`OnDelete`)
- Many-to-many для ParcelWatcher

#### DataSeeder

```
Infrastructure/Seed/
└── DataSeeder.cs
```

Заполняет БД тестовыми данными при первом запуске. Использует библиотеку **Bogus** для генерации реалистичных данных.

Генерирует:
- **50 адресов** в нескольких странах
- **200 посылок** с реалистичным распределением статусов
- Полные цепочки TrackingEvents для каждой посылки
- DeliveryConfirmation для доставленных посылок
- **30 watchers** (подписчиков на посылки)

Seed выполняется только один раз — если в таблице `Parcels` уже есть данные, сидер пропускает выполнение.

#### Migrations

```
Infrastructure/Migrations/
└── 20260309180709_InitialCreate.cs  (+ Designer + Snapshot)
```

Автоматически сгенерированный EF Core код для создания схемы БД. Применяется при запуске через `db.Database.MigrateAsync()`.

---

### 4. ParcelTrackingAPI.API

**Точка входа. Зависит от всех трёх слоёв.**

Отвечает за HTTP: принять запрос, распарсить, вызвать нужный сервис, вернуть ответ.

#### Program.cs

Главный файл конфигурации. Настраивает:
1. Все сервисы (DI-контейнер)
2. Pipeline обработки запросов (порядок middleware важен)
3. Запускает миграции и seed при старте

**Порядок middleware в pipeline:**
```
CorrelationIdMiddleware        ← добавляет X-Correlation-Id к каждому запросу
    ↓
ExceptionHandlingMiddleware    ← ловит все необработанные исключения → Problem Details
    ↓
Scalar UI + OpenAPI            ← только в Development (/scalar/v1, /openapi/v1.json)
    ↓
ResponseCompression            ← gzip/br сжатие ответов
    ↓
ResponseCaching                ← HTTP-кэширование для [ResponseCache]
    ↓
CORS                           ← заголовки для браузеров
    ↓
RateLimiter                    ← 100 req/min per IP, 429 если превышен
    ↓
Authentication (ApiKey)        ← ApiKeyAuthenticationHandler — проверяет X-Api-Key
    ↓
Authorization                  ← [Authorize]/[AllowAnonymous] на контроллерах
    ↓
Controllers                    ← бизнес-логика
    ↓
HealthChecks (/health/*)       ← без ApiKey, три маршрута
```

#### Controllers

```
API/Controllers/
├── AddressesController.cs
├── ParcelsController.cs
├── TrackingController.cs
└── AnalyticsController.cs
```

| Файл | Маршрут | Auth | Эндпоинтов |
|---|---|---|---|
| `AddressesController.cs` | `/api/v1/addresses` | `[Authorize]` | 5 (CRUD) |
| `ParcelsController.cs` | `/api/v1/parcels` | `[Authorize]` | 12 |
| `TrackingController.cs` | `/api/tracking` | `[AllowAnonymous]` | 1 |
| `AnalyticsController.cs` | `/api/v1/analytics` | `[Authorize]` | 6 |

Контроллеры тонкие — только:
1. Принять request
2. Валидировать через FluentValidation
3. Вызвать сервис
4. Вернуть правильный HTTP статус

#### Middleware

```
API/Middleware/
├── ApiKeyAuthenticationHandler.cs
├── CorrelationIdMiddleware.cs
└── ExceptionHandlingMiddleware.cs
```

**ApiKeyAuthenticationHandler** — реализует `AuthenticationHandler<AuthenticationSchemeOptions>`. Читает заголовок `X-Api-Key`, сравнивает с конфигом `ApiKey`. Зарегистрирован как схема `"ApiKey"`. Защита на уровне `[Authorize]` — публичные эндпоинты помечены `[AllowAnonymous]`.

**CorrelationIdMiddleware** — читает или генерирует `X-Correlation-Id` для сквозной трассировки запросов. Добавляет ID в заголовок ответа.

**ExceptionHandlingMiddleware** — глобальный обработчик исключений. Перехватывает любое необработанное исключение и возвращает клиенту JSON в формате Problem Details (RFC 7807):

| Исключение | HTTP код |
|---|---|
| `InvalidStatusTransitionException` | 422 Unprocessable Entity |
| `TerminalStatusException` | 422 Unprocessable Entity |
| `DomainException` | 400 Bad Request |
| `ArgumentException` | 400 Bad Request |
| Любое другое | 500 Internal Server Error |

#### Extensions

```
API/Extensions/
├── ServiceExtensions.cs
└── SwaggerExtensions.cs
```

**ServiceExtensions** — регистрирует все сервисы в DI-контейнере:
- `AddApplicationServices()` — все сервисы Application слоя + FluentValidation validators + IMemoryCache
- `AddInfrastructure()` — DbContext с PostgreSQL + IApplicationDbContext

**SwaggerExtensions** — вспомогательные методы конфигурации. OpenAPI-документация раздаётся через `Microsoft.AspNetCore.OpenApi` (built-in), интерактивный UI — **Scalar** (`/scalar/v1`).

---

## Схема базы данных

```
┌──────────────────────┐        ┌──────────────────────────┐
│       Addresses      │        │          Parcels          │
│──────────────────────│        │──────────────────────────│
│ Id (PK)              │◄───────│ ShipperAddressId (FK)     │
│ Street1              │        │ RecipientAddressId (FK)   │
│ Street2              │◄───────│                          │
│ City                 │        │ Id (PK)                  │
│ State                │        │ TrackingNumber (UQ)       │
│ PostalCode           │        │ Status                   │
│ CountryCode          │        │ ServiceType              │
│ IsResidential        │        │ Weight / WeightUnit       │
│ ContactName          │        │ Length/Width/Height       │
│ CompanyName          │        │ DimensionUnit            │
│ Phone / Email        │        │ Currency / DeclaredValue  │
│ CreatedAt/UpdatedAt  │        │ DeliveryAttempts         │
└──────────────────────┘        │ EstimatedDeliveryDate    │
                                │ ActualDeliveryDate       │
                                │ CreatedAt/UpdatedAt      │
                                └────────────┬─────────────┘
                                             │ 1
                       ┌─────────────────────┼─────────────────────┐
                       │                     │                     │
                       │ *                   │ 0..1                │ *
             ┌─────────┴──────┐   ┌──────────┴────────┐  ┌────────┴──────────┐
             │ TrackingEvents │   │DeliveryConfirmation│  │ ParcelContentItems│
             │────────────────│   │───────────────────│  │───────────────────│
             │ Id (PK)        │   │ Id (PK)           │  │ Id (PK)           │
             │ ParcelId (FK)  │   │ ParcelId (FK)     │  │ ParcelId (FK)     │
             │ EventType      │   │ ReceivedBy        │  │ HsCode            │
             │ Timestamp      │   │ SignatureImage     │  │ Description       │
             │ Description    │   │ DeliveryLocation  │  │ Quantity          │
             │ LocationCity/  │   │ DeliveredAt       │  │ UnitValue         │
             │  State/Country │   │ CreatedAt         │  │ Currency/Weight   │
             │ DelayReason    │   └───────────────────┘  │ CountryOfOrigin   │
             └────────────────┘                          └───────────────────┘

        ┌──────────────────────────────────────┐
        │           ParcelWatchers             │  (many-to-many через join table)
        │──────────────────────────────────────│
        │ Id (PK)                              │
        │ Email / Name                         │
        │ CreatedAt                            │
        └──────────────────────────────────────┘
```

---

## Поток запроса (Request Flow)

Пример: `POST /api/v1/parcels` (регистрация посылки)

```
Client
  │
  ▼ HTTP Request
CorrelationIdMiddleware
  │
  ▼
ExceptionHandlingMiddleware (обёртывает всё)
  │
  ▼
RateLimiter (проверяет лимит)
  │
  ▼
ApiKeyAuthenticationHandler (проверяет X-Api-Key)
  │
  ▼
Authorization ([Authorize] на контроллере)
  │
  ▼
ParcelsController.Register()
  │
  ├─ FluentValidation (RegisterParcelValidator)
  │    ← если ошибки → 400 Bad Request
  │
  ├─ AddressService.ExistsAsync(shipperAddressId)
  │    ← если нет → 404 Not Found
  │
  ├─ AddressService.ExistsAsync(recipientAddressId)
  │    ← если нет → 404 Not Found
  │
  ▼
ParcelService.RegisterAsync()
  │
  ├─ TrackingNumberGenerator.Generate() → PKT + 12 chars
  ├─ EstimatedDeliveryService.Calculate()
  ├─ db.Parcels.Add(parcel)
  ├─ db.TrackingEvents.Add(LabelCreated event)
  └─ db.SaveChangesAsync()
  │
  ▼
201 Created + ParcelDto (JSON)
```

---

## Аутентификация

Аутентификация реализована через **`ApiKeyAuthenticationHandler`** — стандартный `AuthenticationHandler<AuthenticationSchemeOptions>` из ASP.NET Core. Схема называется `"ApiKey"`.

- Контроллеры с данными: `[Authorize]` (`AddressesController`, `ParcelsController`, `AnalyticsController`)
- Публичные: `[AllowAnonymous]` (`TrackingController`)
- Health checks: доступны без ключа (не затронуты авторизацией)

---

## Конфигурация

### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=...;Database=...;Username=...;Password=..."
  },
  "ApiKey": "your-key-here"
}
```

### appsettings.Development.json
Переопределяет для локальной разработки:
- БД: `parceltracking_dev` на `localhost:5432`
- API Key: `dev-api-key-12345`
- Порт: `http://localhost:5010`
- Расширенное логирование EF Core запросов

---

## Принципы, которые соблюдены

| Принцип | Как реализован |
|---|---|
| **Single Responsibility** | Каждый класс делает одно: сервис = логика, контроллер = HTTP, validator = правила |
| **Dependency Inversion** | Сервисы работают через `IApplicationDbContext`, не знают о PostgreSQL |
| **Open/Closed** | Новый тип исключения — добавить строку в switch, не менять middleware |
| **DRY** | Маппинг в одном месте (MapToDto), адресная валидация централизована в `AddressValidatorBase` |
| **Fail Fast** | Валидация на входе, доменные исключения немедленно |
