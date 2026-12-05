# AuthorizationModule

Учебный проект: сервис пользователей, сервис продуктов, API Gateway и Keycloak. Пользователи сайта и API хранятся в одном realm Keycloak `example`.

## Запуск всей системы

Нужен Docker Desktop с Linux-контейнерами и Docker Compose v2. Для сборки образов нужен интернет. .NET SDK на компьютере для этого способа не нужен.

Из корня репозитория:

```powershell
docker compose up --build -d --wait --wait-timeout 600
```

Первый запуск дольше обычного: Docker скачивает образы, собирает приложения, а PostgreSQL для продуктов и Keycloak создают свои базы. Миграция базы продуктов применяется автоматически. Готовность можно проверить командой `docker compose ps`.

| Что открыть | Адрес |
| --- | --- |
| Регистрация и вход через Keycloak | http://localhost:5005/account |
| API пользователей в Scalar | http://localhost:5005/scalar/v1 |
| API продуктов в Scalar | http://localhost:5256/scalar/v1 |
| Проверка API Gateway | http://localhost:5070/health |
| Админка Keycloak | http://localhost:8080 |
| OpenSearch Dashboards | http://localhost:5601 |

Учебные учётные данные: Keycloak — `admin / admin`, OpenSearch — `admin / MyStr0ng!Pass`. Настройки предназначены для локальной демонстрации; опубликованные порты доступны только с этого компьютера.

Логи и остановка:

```powershell
docker compose logs --tail 100 authorization products gateway keycloak
docker compose down
```

Обычная остановка сохраняет базы и пользователей. Повторный запуск использует сохранённые данные.

## Проверка Keycloak

1. Открыть http://localhost:5005/account и нажать «Регистрация».
2. Заполнить форму Keycloak: имя пользователя, email, имя, фамилию и пароль.
3. После регистрации приложение покажет профиль с именем и email.
4. Вернуться на `/account`, нажать «Выйти». Запрос `/account/me` теперь должен вернуть 401.
5. Нажать «Войти» и использовать созданную учётную запись. Профиль снова должен открыться.

Realm `example` и клиент `example-app` импортируются при первом запуске. Пользователи сохраняются в Docker volume `keycloak_data`. Изменения файла импорта не перезаписывают уже существующий realm, поэтому приложение при запуске включает API-вход и для ранее созданного realm.

Раздел `/account` и API пользователей используют одни учётные записи Keycloak. Можно зарегистрироваться через API и войти через страницу, либо наоборот. Старая PostgreSQL-база пользователей больше не используется и не удаляется автоматически. Если в ней уже были пользователи, они **не переносятся** в Keycloak: им нужно зарегистрироваться заново. API продуктов не требует входа через Keycloak.

## API через шлюз

Использовать порт 5070:

- `POST /api/auth/register` — регистрация в Keycloak;
- `POST /api/auth/login` — вход через Keycloak; ответ содержит `accessToken` и строковый `userId`;
- `PUT /api/auth/user` и `DELETE /api/auth/user/{id}` — изменение и удаление **своей** учётной записи;
- `GET /api/users/created/period?startDate=2026-01-01&endDate=2027-01-01` — пользователи за период;
- `POST /api/products`, `GET /api/products/{id}`, `PUT /api/products/{id}`, `DELETE /api/products/{id}` — продукты.

Для изменения, удаления и списка пользователей передайте заголовок `Authorization: Bearer <accessToken>`. Даты без часового пояса трактуются как UTC. У имени и фамилии максимум 100 символов; email проверяется. Повторная регистрация возвращает 409. Описание продукта можно не передавать: сохраняется пустая строка.

## Тесты

Без установленного .NET SDK:

```powershell
docker compose --profile tests run --build --rm tests
```

Либо с .NET SDK 9:

```powershell
dotnet test AuthorizationTests/AuthorizationTests.csproj -c Release
```

Эти тесты не требуют запущенных PostgreSQL и Keycloak. Они проверяют валидацию, HTTP-ответы и настройку перенаправлений OIDC. GitHub Actions запускает их при push и pull request. Отдельная задача Actions поднимает всю систему с пустыми базами и выполняет проверочный скрипт API.

Проверка настоящих баз и шлюза после запуска Compose:

```powershell
powershell -File scripts/check.ps1
```

Скрипт создаёт временного пользователя в Keycloak и продукт в PostgreSQL, проверяет операции и ошибки валидации, затем удаляет свои записи. Вход через страницу проверяется по шагам выше.

## Если порты уже заняты

Не нужно удалять чужие контейнеры. В PowerShell можно выбрать другие порты:

```powershell
$env:AUTH_PORT = '15005'
$env:PRODUCT_PORT = '15256'
$env:GATEWAY_PORT = '15070'
$env:KEYCLOAK_PORT = '18080'
$env:OPENSEARCH_PORT = '19200'
$env:DASHBOARDS_PORT = '15601'
docker compose -p authorization-check up --build -d --wait --wait-timeout 600
powershell -File scripts/check.ps1 -GatewayUrl http://localhost:15070
```

Тогда регистрация находится на http://localhost:15005/account, а админка Keycloak — на http://localhost:18080. Порты выбираются до первого запуска realm: при смене порта существующий клиент Keycloak автоматически не перенастраивается.

Для такой отдельной проверки Compose создаёт новые volumes. Чтобы остановить её и сохранить данные: `docker compose -p authorization-check down`. Для полного сброса **только данных проверочного проекта**: `docker compose -p authorization-check down -v`. Следующий запуск снова создаст пустые базы и применит миграцию продуктов.

## Запуск из IDE

Можно запускать приложения из IDE, если PostgreSQL для продуктов доступен на порту 5437, а Keycloak — на 8080. Для API пользователей нужно задать `Keycloak__AdminUsername` и `Keycloak__AdminPassword` с учётными данными администратора Keycloak. Если realm уже создан и API-вход ещё не включён, задайте `Keycloak__EnableApiLoginOnStartup=true`. Для продуктов схему нужно подготовить командой `dotnet ef database update --project ProductService/ProductService/ProductService.csproj`. Контейнерный PostgreSQL из общего Compose наружу не публикуется, поэтому этот режим не нужно смешивать с общим Docker-запуском на тех же портах приложений.

Отдельный запуск только продуктов и их базы: `docker compose -f ProductService/compose.yaml up --build -d`. Для всей системы используется корневой `compose.yaml`.
