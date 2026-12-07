# JobTracker REST API

RESTful веб-застосунок для обліку та відстеження відгуків на вакансії, побудований за принципами Clean Architecture та CQRS на платформі .NET 10.

**Актуальність**: замінить excel-таблички та дозволить зберігати файли. 

---

## Мапінг ролей на сутності

| Роль у моделі | Сутність JobTracker | Таблиця в БД | Маршрут |
| --- | --- | --- | --- |
| Main (основна) | `JobApplication` — заявка на вакансію | `job_applications` | `/applications` |
| Group (довідник) | `Company` — компанія-роботодавець | `companies` | `/companies` |
| Group (довідник) | `Skill` — технологія або навичка | `skills` | `/skills` |
| Link (зв'язок M:N) | `ApplicationSkill` — навички вакансії | `application_skills` | — |
| Attachment (вкладення) | `ApplicationDocument` — резюме, тестові, скріншоти | `application_documents` | `/applications/{id}/documents`, `/images` |
| History (історія змін) | `ApplicationStatusHistory` — аудит зміни статусів | `application_status_histories` | `/applications/{id}/status` |
| Attributes (атрибути) | `ApplicationAttributes` (owned value object) | колонка `attributes` (`jsonb`) | — |

---

## Доменна модель та атрибути сутностей

Усі сутності мають приватні конструктори, фабричні методи `New(...)`, типізовані ідентифікатори (`JobApplicationId`, `CompanyId`, `SkillId`, `ApplicationDocumentId`, `ApplicationStatusHistoryId` на базі `record` поверх `Guid`) та зберігають часові мітки в UTC. `ApplicationStatus`, `WorkFormat`, `EmploymentType` і `Currency` — доменні Value Objects на базі `Domain.Common.ValueObject`.

### 1. `JobApplication` (основна сутність)

| Поле | Тип | Обмеження та опис |
| --- | --- | --- |
| `Id` | `JobApplicationId` | PK |
| `CompanyId` | `CompanyId` | FK → `companies` (`OnDelete: Restrict`) |
| `Title` | `string` | обов'язкове, 1–255 символів, унікальне |
| `Description` | `string?` | необов'язкове, до 500 символів |
| `Status` | `ApplicationStatus` (Value Object) | поточний статус (`Applied`, `TestTask`, `Interview`, `Offer`, `Rejected`, `Withdrawn`) |
| `WorkFormat` | `WorkFormat?` (Value Object) | формат роботи (`Remote`, `Hybrid`, `Office`) |
| `EmploymentType` | `EmploymentType?` (Value Object) | тип зайнятості (`FullTime`, `PartTime`, `Internship`, `Freelance`, `Contract`) |
| `AppliedAt` | `DateOnly` | дата подачі заявки |
| `CreatedAt` | `DateTime` (UTC) | дата створення запису |
| `UpdatedAt` | `DateTime?` (UTC) | оновлюється при зміні деталей або статусу |
| `Attributes` | `ApplicationAttributes` | owned-об'єкт у колонці `attributes` (`jsonb`) |

### 2. `ApplicationAttributes` (owned value object, `jsonb`)

Зберігається в одній колонці `attributes` формату `jsonb` через `OwnsOne(...).ToJson(...)`. Усі властивості необов'язкові (`nullable`):

| Поле (JSON-ключ) | Тип | Приклад |
| --- | --- | --- |
| `SalaryMin` (`salary_min`) | `decimal?` | `1500` |
| `SalaryMax` (`salary_max`) | `decimal?` | `2500` |
| `Currency` (`currency`) | `Currency?` (Value Object) | `USD` / `EUR` / `UAH` |
| `Location` (`location`) | `string?` | `"Kyiv / Remote"` |
| `Source` (`source`) | `string?` | `"Djinni"`, `"LinkedIn"` |
| `VacancyUrl` (`vacancy_url`) | `string?` | валідний `http`/`https` URL |
| `Priority` (`priority`) | `int?` | `1`–`5` |
| `ResponseDeadline` (`response_deadline`) | `DateOnly?` | `"2026-12-25"` |

### 3. `Company` та `Skill` (довідники)

* **`Company`:** `Id` (`CompanyId`, PK), `Name` (`string`, до 255 символів, унікальне без урахування регістру через `citext`), `Website` (`string?`, валідний URL до 500 символів), `Notes` (`string?`, до 4000 символів), `CreatedAt`, `UpdatedAt?`.
* **`Skill`:** `Id` (`SkillId`, PK), `Name` (`string`, до 255 символів, унікальне без урахування регістру через `citext`), `CreatedAt`.

### 4. `ApplicationSkill`, `ApplicationDocument`, `ApplicationStatusHistory`

* **`ApplicationSkill`:** зв'язок багато-до-багатьох зі складеним первинним ключем `(JobApplicationId, SkillId)`. Видаляється каскадно разом із заявкою.
* **`ApplicationDocument`:** `Id`, `JobApplicationId` (FK, cascade), `OriginalName`, `StoredExtension`, `ContentType`, `SizeBytes`, `ContentHash` (унікальний індекс у межах заявки для захисту від дублікатів файлів), `UploadedAt` (UTC).
* **`ApplicationStatusHistory`:** `Id`, `JobApplicationId` (FK, cascade), `OldStatus`, `NewStatus`, `ChangedAt` (UTC). Автоматично створюється під час зміни статусу заявки.

---

## Ендпоінти API

### Skills (`/skills`)

| Метод і маршрут | Опис | Коди відповідей |
| --- | --- | --- |
| `GET /skills` | Отримати список усіх навичок | `200` |
| `GET /skills/{id}` | Отримати навичку за ідентифікатором | `200`, `400`, `404` |
| `POST /skills` | Створити нову навичку (регістронезалежна унікальність) | `201`, `400`, `409` |

### Companies (`/companies`)

| Метод і маршрут | Опис | Коди відповідей |
| --- | --- | --- |
| `GET /companies` | Отримати список усіх компаній | `200` |
| `GET /companies/{id}` | Отримати компанію за ідентифікатором | `200`, `400`, `404` |
| `POST /companies` | Створити нову компанію | `201`, `400`, `409` |
| `PUT /companies/{id}` | Оновити назву, сайт та нотатки компанії | `200`, `400`, `404`, `409` |

### Job Applications (`/applications`)

| Метод і маршрут | Опис | Коди відповідей |
| --- | --- | --- |
| `GET /applications` | Список усіх заявок із компаніями, навичками та атрибутами | `200` |
| `GET /applications/{id}` | Детальна інформація про заявку, документи та історію статусів | `200`, `400`, `404` |
| `POST /applications` | Створити заявку з навичками та `jsonb`-атрибутами | `201`, `400`, `404`, `409` |
| `PUT /applications/{id}` | Оновити деталі заявки, атрибути та перелік навичок | `200`, `400`, `404`, `409` |
| `PATCH /applications/{id}/status` | Змінити статус заявки із записом в `ApplicationStatusHistory` | `200`, `400`, `404` |
| `DELETE /applications/{id}` | Видалити заявку, історію, зв'язки та вкладені файли | `204`, `400`, `404` |
| `POST /applications/filter` | Пошук за назвою, описом, компанією, навичкою, статусом, форматом роботи та діапазонами дат | `200`, `400` |

### Вкладені файли та зображення (`/applications/{id}/...`)

| Метод і маршрут | Опис | Коди відповідей |
| --- | --- | --- |
| `POST /applications/{id}/images` | Завантажити зображення (`multipart/form-data`, поле `file`: `.png`, `.jpg`, `.jpeg`, `.webp`) | `201`, `400`, `404`, `409` |
| `POST /applications/{id}/documents` | Завантажити документ (`multipart/form-data`, поле `file`: `.pdf`, `.doc`, `.docx`, `.txt`) | `201`, `400`, `404`, `409` |
| `GET /applications/{id}/documents/{documentId}` | Завантажити файл із коректним `Content-Type` | `200`, `400`, `404` |
| `DELETE /applications/{id}/documents/{documentId}` | Видалити запис документа та файл зі сховища | `204`, `400`, `404` |

---

## Особливості реалізації

* **Робота з файлами:** фізичні файли зберігаються через абстракцію `IFileStorage` (`LocalFileStorage`) за відносним шляхом `{applicationId}/{documentId}{extension}` відносно кореня сховища (`FileStorageSettings`). Дублікати файлів у межах однієї заявки блокуються за SHA-256 хешем вмісту (`409 Conflict`).
* **Функціональна обробка помилок:** бізнес-помилки не кидаються винятками, а повертаються з обробників як `Either<TError, TResult>` (`LanguageExt`) і перетворюються у відповідні HTTP-статуси (`404`, `409`, `500`). Помилки валідації перехоплюються `ValidationExceptionFilter` та `EmptyGuidFilter` і повертаються у форматі `ValidationProblemDetails` (`400 Bad Request`).
* **Фільтрація:** `POST /applications/filter` будує SQL-запит динамічно на стороні БД без відстеження змін (`AsNoTracking`), виконує регістронезалежний пошук підрядків (`ILike` з екрануванням спецсимволів `%` та `_`) і перевіряє включні межі дат у UTC.
* **Smart Enums:** `ApplicationStatus`, `WorkFormat`, `EmploymentType` і `Currency` реалізовані як Value Objects на базі `Domain.Common.ValueObject`. Фабрики `From(...)` нормалізують регістр до канонічного значення, `IsValid(...)` використовується для FluentValidation, а EF Core зберігає їхні початкові рядкові значення для сумісності з PostgreSQL і JSON API.

---

## Технології та структура рішення

* **Платформа та фреймворк:** .NET 10, ASP.NET Core Web API (Controllers)
* **База даних та ORM:** PostgreSQL, Entity Framework Core (`Npgsql`, `EFCore.NamingConventions` у `snake_case`)
* **Патерни та бібліотеки:** MediatR (CQRS), FluentValidation, LanguageExt.Core (`Either`, `Option`), Swashbuckle (Swagger UI)
* **Тестування:** xUnit, Testcontainers (`PostgreSqlContainer`), FluentAssertions, `WebApplicationFactory`

```text
JobTracker/
├── src/
│   ├── Domain/          # Доменні сутності, strongly-typed IDs, owned attributes, переліки
│   ├── Application/     # CQRS-команди, обробники, валідатори, інтерфейси запитів і репозиторіїв
│   ├── Infrastructure/  # EF Core DbContext, конфігурації, міграції, репозиторії, файлове сховище
│   └── Api/             # Контролери, DTO, фільтри винятків, мапінг помилок, конфігурація DI
└── tests/
    ├── Tests.Data/            # Фабрики тестових сутностей та файлів
    ├── Tests.Common/          # WebApplicationFactory з PostgreSqlContainer та тестові заглушки
    └── Api.Tests.Integration/ # Інтеграційні тести контролерів, статусів, документів та фільтрації
```

---

## Локальний запуск та тестування

### 1. Налаштування та запуск API

Вкажіть рядок підключення до PostgreSQL у `src/Api/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=jobtracker;Username=postgres;Password=postgres"
  }
}
```

Запустіть проєкт (міграції застосовуються автоматично при старті):

```bash
dotnet run --project src/Api/Api.csproj
```

Документація Swagger UI доступна у режимі Development за адресою `http://localhost:<порт>/swagger`.

### 2. Запуск інтеграційних тестів

Потрібні лише .NET 10 SDK та запущений Docker (Testcontainers автоматично піднімає ізольовані контейнери PostgreSQL для кожного тестового класу):

```bash
dotnet test
```

Тести покривають CRUD-операції для компаній, навичок і заявок, регістронезалежну унікальність, історію зміни статусів, завантаження/скачування/видалення файлів та всі параметри фільтрації.

---

## Подальший розвиток (у планах)

Архітектура проєкту підготовлена до наступних розширень:

* **Користувачі та автентифікація (`User`):** додавання сутності користувача (`UserId`, `Email`, `PasswordHash`, `Role`), реєстрації, логіну та прив'язки заявок до конкретного власника (`UserId`), щоб кожен користувач бачив і редагував лише власні відгуки.
* **Правила переходів статусів:** додавання доменної перевірки допустимих переходів між етапами заявки.
* **Аналітика та статистика:** агреговані звіти по конверсії етапів (кількість відгуків, співбесід, оферів за період) та нагадування про `ResponseDeadline`.
* **Завантаження вакансій із зовнішнього API** для перегляду та швидкого створення відгуків.