# Timescale API

WebAPI (.NET 9) для загрузки CSV с timescale-данными обработки, сохранения в PostgreSQL и получения агрегированных результатов.

Репозиторий: https://github.com/pozikt/WebAPI

## Требования

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (для PostgreSQL)

## Стек

- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- Swagger (Swashbuckle)

## Структура решения

```
TimescaleApi/           — WebAPI-приложение
TimescaleApi.Tests/     — unit-тесты
samples/sample.csv      — пример входного файла
docker-compose.yml      — PostgreSQL
```

## Быстрый старт

### 1. Клонирование

```bash
git clone https://github.com/pozikt/WebAPI.git
cd WebAPI
```

### 2. PostgreSQL

Убедитесь, что порт **5432** свободен (иначе Docker не поднимет контейнер).

```bash
docker compose up -d
```

Проверка:

```bash
docker ps --filter "name=timescale-api-db"
```

Строка подключения по умолчанию (`TimescaleApi/appsettings.json`):

```
Host=localhost;Port=5432;Database=timescale_api;Username=postgres;Password=postgres
```

При необходимости измените логин/пароль в `appsettings.json` и в `docker-compose.yml`.

### 3. Запуск API

```bash
dotnet run --project TimescaleApi
```

- Swagger UI: http://localhost:5003
- При старте EF-миграции применяются автоматически

### 4. Тесты

```bash
dotnet test
```

## API

### 1. Загрузка CSV

`POST /api/files/upload`  
`multipart/form-data`, поле `file`

Формат CSV:

```
Date;ExecutionTime;Value
2024-06-01T10-00-00.0000Z;1.5;10.0
```

Дата: `yyyy-MM-ddTHH-mm-ss.ffffZ` (в части времени — дефисы, не двоеточия).

Валидация:

- `Date` в диапазоне [01.01.2000; текущий момент]
- `ExecutionTime` ≥ 0
- `Value` ≥ 0
- от 1 до 10 000 строк данных
- все поля обязательны и соответствуют типам

При ошибке валидации изменения откатываются.  
Повторная загрузка файла с тем же именем **перезаписывает** данные в БД.

Сохраняются:

- строки в таблицу `Values`
- интегральные результаты в таблицу `Results` (дельта времени, min Date, средние, медиана, min/max Value)

### 2. Список Results с фильтрами

`GET /api/results`

Query-параметры (все опциональны):

| Параметр | Описание |
|---|---|
| `fileName` | имя файла |
| `firstOperationFrom` / `firstOperationTo` | диапазон времени первой операции |
| `averageValueFrom` / `averageValueTo` | диапазон среднего показателя |
| `averageExecutionTimeFrom` / `averageExecutionTimeTo` | диапазон среднего времени выполнения |

### 3. Последние 10 Values

`GET /api/values/last?fileName=sample.csv`

Сортировка по `Date` по убыванию (самые новые первыми).

## Примеры запросов

Файл: `samples/sample.csv`

```bash
curl -F "file=@samples/sample.csv" http://localhost:5003/api/files/upload

curl "http://localhost:5003/api/results"

curl "http://localhost:5003/api/results?fileName=sample.csv&averageValueFrom=10&averageValueTo=50"

curl "http://localhost:5003/api/values/last?fileName=sample.csv"
```

Через Swagger: откройте http://localhost:5003 и используйте UI.

## Типичные проблемы

| Проблема | Что сделать |
|---|---|
| `password authentication failed for user "postgres"` | Запущен другой PostgreSQL на 5432. Остановите его или поправьте строку подключения. |
| `Bind for 0.0.0.0:5432 failed: port is already allocated` | Порт занят другим контейнером/службой. Освободите 5432: `docker ps`, затем `docker stop <имя>`. |
| Порт API другой | Смотрите `TimescaleApi/Properties/launchSettings.json` |
