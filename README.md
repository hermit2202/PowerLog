# PowerLog

[![CI](https://github.com/hermit2202/PowerLog/actions/workflows/ci.yml/badge.svg)](https://github.com/hermit2202/PowerLog/actions/workflows/ci.yml)

REST API для дневника тренировок по пауэрлифтингу: тренировки, упражнения, подходы и личные рекорды.
Учебно-портфолио проект, разрабатываемый самостоятельно на **C# / ASP.NET Core**.

> **Статус:** в активной разработке. Ниже честно указано, что уже работает, а что ещё нет ([см. статус](#статус-проекта)).

## Что показывает этот проект

| Тема | Как реализовано |
|---|---|
| Многослойная архитектура | `Api` → `Core` ← `Infrastructure`, зависимости направлены внутрь, бизнес-логика не знает про EF Core |
| Работа с БД | EF Core 10 (Code First), PostgreSQL, миграции (применяются автоматически при старте API), имена таблиц и колонок в snake_case, аудит-поля (`CreatedAt/By`, `UpdatedAt/By`) заполняются автоматически в `SaveChangesAsync` |
| Изоляция данных пользователей | Каждый пользователь видит системные упражнения и только свои; чужие данные недоступны (404), системные упражнения защищены от изменения (403) |
| Сохранение истории | Гибридное удаление упражнений: неиспользованное удаляется физически, использованное в тренировках или рекордах — мягко (`IsDeleted`), история не теряется; связи с упражнениями защищены `Restrict` |
| Обработка ошибок | Собственные исключения в бизнес-слое, глобальный `IExceptionHandler` переводит их в HTTP-коды; все ошибки возвращаются в едином формате `ProblemDetails` (`application/problem+json`), детали неожиданных ошибок только в логах |
| Безопасность | JWT Bearer, пароли хешируются BCrypt (минимальная длина 8 символов); вход защищён от перебора паролей: не больше 5 попыток в минуту с одного IP, дальше `429`; CORS ограничен списком разрешённых адресов из конфигурации; email нормализуется и защищён уникальным индексом, а нарушение уникальности (в том числе при одновременных запросах) переводится в `409 Conflict`; тестовые данные создаются только в Development; при локальной разработке секретный ключ хранится вне репозитория (user-secrets / переменные окружения) |
| Паттерны доступа к данным | Repository + Unit of Work; чтение (`IReader`, `AsNoTracking`) отделено от записи (`IWriter`) |
| Тестируемость | Зависимости от времени и текущего пользователя вынесены в `IDateTimeProvider` и `IIdentityProvider`; все даты хранятся в UTC; бизнес-логика покрыта юнит-тестами (xUnit + NSubstitute), а ключевые сценарии API — интеграционными тестами на настоящей PostgreSQL (`WebApplicationFactory` + Testcontainers) |
| Контейнеризация и CI | Многоэтапный `Dockerfile` для API, весь стек поднимается одной командой через Docker Compose; GitHub Actions собирает проект и запускает тесты на каждый push в `master` и каждый pull request |
| Пагинация | Списки отдаются постранично вместе с общим количеством; сортировка однозначная (второй ключ — Id), поэтому порядок записей между страницами стабилен |
| Контракты API | DTO отделены от доменных моделей, маппинг через AutoMapper, валидация через Data Annotations, документация в Swagger |

## Стек

- .NET 10, ASP.NET Core Web API (контроллеры)
- Entity Framework Core 10 + PostgreSQL 17 (Npgsql, EFCore.NamingConventions)
- Docker (многоэтапный образ API) и Docker Compose
- GitHub Actions (сборка и тесты)
- xUnit, NSubstitute, Testcontainers
- JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`), BCrypt.Net-Next
- AutoMapper, Swashbuckle (Swagger UI)

## Архитектура

```
PowerLog.Api               Контроллеры, Program.cs (DI, JWT, CORS, Swagger), обработчик ошибок, провайдеры времени и пользователя
PowerLog.Core              Модели, DTO, интерфейсы репозиториев и сервисов, сервисы с бизнес-логикой, исключения, профиль маппинга
PowerLog.Infrastructure    DbContext, репозитории, Reader/Writer/UnitOfWork, миграции EF Core
PowerLog.UnitTests         Юнит-тесты сервисов и расширений
PowerLog.IntegrationTests  Интеграционные тесты API на временной PostgreSQL в Docker
```

Поток запроса: `Controller → Service → Repository → DbContext`.

### Модель данных

```mermaid
erDiagram
    User ||--o{ Workout : "проводит"
    User ||--o{ PersonalRecord : "устанавливает"
    User |o--o{ Exercise : "создаёт свои"
    Exercise ||--o{ PersonalRecord : "относится к"
    Workout ||--o{ WorkoutExercise : "включает"
    Exercise ||--o{ WorkoutExercise : "выполняется как"
    WorkoutExercise ||--o{ Set : "состоит из"
```

Упражнение без владельца (`UserId = null`) — системное, общее для всех: приседания, жим лёжа, становая тяга.
Тип упражнения (`ExerciseType`): `Squat`, `BenchPress`, `DeadLift`, `Accessory`.

## Быстрый старт

```bash
git clone https://github.com/hermit2202/PowerLog.git
cd PowerLog
```

### Вариант 1. Всё в Docker (проще всего)

**Требования:** Docker.

```bash
docker compose up --build
```

Команда собирает образ API, поднимает PostgreSQL и API; миграции применяются автоматически при старте.

- Swagger UI: http://localhost:8080/swagger
- Тестовый пользователь (создаётся при запуске в режиме Development): `test@example.com` / `password123`
- Остановить: `Ctrl+C`; сбросить данные базы: `docker compose down -v`

> В `docker-compose.yml` указан **демонстрационный** секретный ключ JWT, он предназначен только для локального запуска.
> В реальном окружении его нужно заменить своим (переменная `JwtSettings__SecretKey`), а режим `Development` отключить.

### Вариант 2. Локальная разработка (API через `dotnet run`, база в Docker)

**Требования:** .NET 10 SDK, Docker.

```bash
# 1. поднять только PostgreSQL в контейнере
docker compose up -d db

# 2. задать секретный ключ для подписи JWT (один раз на компьютере, не короче 32 символов)
dotnet user-secrets set "JwtSettings:SecretKey" "<случайная строка не короче 32 символов>" --project PowerLog.Api

# 3. запустить API (миграции применятся автоматически)
dotnet run --project PowerLog.Api
```

Swagger UI (в режиме Development): http://localhost:5152/swagger

Строка подключения для локальной разработки лежит в `appsettings.Development.json` и совпадает с настройками из `docker-compose.yml`.
Секретный ключ JWT в этом варианте в репозитории не хранится: без шага 2 приложение не запустится и сообщит, что ключ не настроен.
При первом запуске в режиме Development создаётся тестовый пользователь `test@example.com` / `password123`.

Для другого окружения строку подключения и JWT-ключ можно передать через переменные окружения:

```bash
export ConnectionStrings__DefaultConnection="Host=<хост>;Port=5432;Database=powerlog;Username=<пользователь>;Password=<пароль>"
export JwtSettings__SecretKey="<случайная строка не короче 32 символов>"
# адреса клиентов, которым разрешено обращаться к API из браузера (CORS); по умолчанию список пуст
export Cors__AllowedOrigins__0="<адрес клиента, например https://example.com>"
```

Список разрешённых адресов для CORS лежит в настройках `Cors:AllowedOrigins`: в `appsettings.Development.json` для разработки указан `http://localhost:3000`, в остальных окружениях он по умолчанию пуст. Запросы из `curl`, Postman и Swagger этот список не затрагивает: он ограничивает только обращения со сторонних сайтов из браузера.

### Пример использования

Адрес зависит от способа запуска: `http://localhost:8080` в Docker, `http://localhost:5152` при `dotnet run`.

```bash
BASE_URL=http://localhost:8080

# регистрация
curl -X POST $BASE_URL/api/users/register \
  -H "Content-Type: application/json" \
  -d '{"userName":"athlete","email":"athlete@example.com","password":"strongpass1"}'

# вход (в ответе поле jwtToken)
curl -X POST $BASE_URL/api/users/login \
  -H "Content-Type: application/json" \
  -d '{"email":"athlete@example.com","password":"strongpass1"}'

# создание своего упражнения (type: 0 Squat, 1 BenchPress, 2 DeadLift, 3 Accessory)
curl -X POST $BASE_URL/api/exercises \
  -H "Authorization: Bearer <jwtToken>" -H "Content-Type: application/json" \
  -d '{"name":"Жим гантелей","type":3}'

# список упражнений: вторая страница по 2 записи
curl "$BASE_URL/api/exercises?page=2&pageSize=2" \
  -H "Authorization: Bearer <jwtToken>"
```

Полный сценарий проверки API (изоляция пользователей, коды 401/403/404/409, мягкое удаление, нормализация email) — в файле `PowerLog.Api/PowerLog.Api.http`, запускается из Rider или VS Code на чистой базе (`docker compose down -v`, затем вариант 2).

## Тесты

```bash
dotnet test
```

Для интеграционных тестов нужен запущенный Docker. Без него можно запустить только юнит-тесты:

```bash
dotnet test PowerLog.UnitTests
```

- **`PowerLog.UnitTests`, 54 теста:** сервисы пользователей, упражнений, тренировок и личных рекордов, генерация JWT, расширения для работы с датами. Зависимости подменяются через NSubstitute, а маппинг и хеширование паролей проверяются на реальных реализациях.
- **`PowerLog.IntegrationTests`, 12 тестов:** настоящие HTTP-запросы к API, которое работает с временной PostgreSQL в контейнере (Testcontainers). Проверяются регистрация и вход, доступ без токена, сортировка и пагинация, валидация, запрет удаления системных упражнений, недоступность чужих тренировок и фильтр рекордов.

Тесты запускаются в GitHub Actions на каждый push в `master` и на каждый pull request; ветка `master` защищена: слить изменения можно только при зелёной сборке.

## API

Все эндпоинты, кроме регистрации и входа, требуют заголовок `Authorization: Bearer <token>`.
Ошибки возвращаются в формате `ProblemDetails` (`application/problem+json`).

| Ресурс | Методы |
|---|---|
| `/api/users` | `POST /register`, `POST /login`, `GET /me` |
| `/api/exercises` | `GET`, `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}` |
| `/api/workouts` | `GET`, `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}` |
| `/api/personalrecords` | `GET ?exerciseId=`, `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}` |

Списки (`GET` без `id`) возвращаются постранично. Параметры: `page` (по умолчанию 1) и `pageSize` (по умолчанию 6, максимум 100):

```json
{
  "items": [],
  "page": 1,
  "pageSize": 6,
  "totalCount": 0,
  "totalPages": 0
}
```

Для рекордов `exerciseId` необязателен: без него возвращаются рекорды по всем упражнениям.

## Статус проекта

**Реализовано**
- Регистрация, вход, JWT-аутентификация
- CRUD для упражнений, тренировок и личных рекордов
- Системные и пользовательские упражнения, проверка владельца на всех эндпоинтах
- Гибридное (мягкое) удаление упражнений с сохранением истории
- PostgreSQL, миграции БД (применяются при старте), автоматический аудит изменений
- Единая обработка ошибок (`ProblemDetails`) и валидация
- Уникальный нормализованный email, seed только в Development
- Ограничение CORS по списку разрешённых адресов из конфигурации
- Минимальная длина пароля 8 символов
- Корректный `409 Conflict` при регистрации с занятым email, в том числе при одновременных запросах
- Ограничение частоты запросов на вход
- Пагинация списков упражнений, тренировок и рекордов
- 54 юнит-теста (xUnit + NSubstitute) и 12 интеграционных (WebApplicationFactory + Testcontainers)
- Docker-образ API и запуск всего стека через Docker Compose
- CI на GitHub Actions: сборка и тесты на каждый push и pull request

**В работе**
- API для упражнений внутри тренировки и подходов (сущности и репозитории готовы, сервисов и эндпоинтов пока нет)

**Пока не реализовано**
- Расчёт статистики (тоннаж, прогресс)

## Планы

1. Упражнения и подходы внутри тренировки
2. Статистика: тоннаж за тренировку и за неделю, оценка 1ПМ
3. Роли «спортсмен / тренер»: спортсмен даёт тренеру временный ключ доступа, тренер видит тренировки и отправляет план
4. Клиент: Telegram-бот / Mini App

## Автор

Студентка 3 курса ПКГХ (Санкт-Петербург), специальность «Информационные системы и программирование».
GitHub: [hermit2202](https://github.com/hermit2202)
