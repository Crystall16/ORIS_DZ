## Домашние задания

- HomeWork_1 — HTML и CSS. Вёрстка сайтов: «Страница поиска» + «Документация» (Satisfactory).
- HomeWork_2 — HttpListener. Практика 1. Создание HTTP-сервера на C#. Настройки сервера, постоянное прослушивание запросов, возврат страницы поиска.
- HomeWork_3 — HttpListener. Практика 2. Работа со статическими файлами, HTTP-заголовками и MIME-типами. Обработка 404. Вёрстка Steam.
- HomeWork_4 — HttpListener. Практика 3. Реализация паттерна Chain of Responsibility. StaticFilesHandler, NotFoundHandler, рефакторинг HTTP-сервера.
- HomeWork_5 — HttpListener. Практика 4. Маршрутизация HTTP-запросов, контроллеры и атрибуты. Передача параметров Query и Body. Отправка тестового сообщения на почту.
- HomeWork_6 — HttpListener. Практика 5. Реализация BaseController, IHttpResult, HtmlResult, JsonResult.
- HomeWork_7 — HttpListener. Практика 6. Выделение Framework в библиотеку классов. Разработка собственного HTML-шаблонизатора, условия и циклы.
- HomeWork_8 — HttpListener. Практика 7. Модульное тестирование MSTest. Покрытие HTTP-фреймворка и HTML-шаблонизатора тестами.
- HomeWork_9 — HttpListener. Практика 8. ADO.NET. Разработка собственной мини-ORM: универсальные INSERT, UPDATE, DELETE и модульные тесты.
- HomeWork_10 — HttpListener. Практика 10. Управление состоянием: HTTP Cookie, пользовательские сеансы (IUserSessionService, UserSessionService), вход и выход (AuthController), атрибут [Authorize] и проверка в ControllersHandler. Решение MiniHttpServer: Framework, HtmlTemplating, ORM и модульные тесты MSTest (сеансы, [Authorize], полный сценарий входа и выхода, шаблонизатор, ORM).
- HomeWork_11 — DotAndGame. Практика 11. TCP-сокеты: консольный TCP-чат (сервер и клиент по Metanit) и перенос клиента в .NET MAUI (TcpChatClient, ввод имени, список сообщений в CollectionView).
- HomeWork_12 — DotAndGame. Практика 12. Игровое поле в .NET MAUI (GraphicsView), JSON-протокол поверх TCP, синхронизация списка игроков и точек между клиентами, цвета игроков, GameState и модульные тесты MSTest.

Контрольная работа находится в папке controlnaja.

Семестровая работа №2 (Reversi4: реверси на 4 игрока, TCP-сервер с собственным протоколом и клиент на .NET MAUI) находится в папке SemesterWork_2, инструкции по запуску в SemesterWork_2/README.md.

## Как запустить

Нужен .NET 10 SDK.

### HomeWork_10

```bash
cd HomeWork_10/MiniHttpServer
dotnet run --project MiniHttpServer   # http://127.0.0.1:5000/
dotnet test                           # все модульные тесты
```

### HomeWork_11 и HomeWork_12 (DotAndGame)

Сервер слушает порт 8888. Сначала запустите сервер, затем несколько клиентов (каждый в своём окне):

```bash
cd HomeWork_12/DotAndGame             # или HomeWork_11/DotAndGame
dotnet run --project DotAndGame.Server
dotnet run --project DotAndGame.Client.Console   # консольный клиент, можно запускать 4 раза
dotnet test DotAndGame.Server.UnitTests          # только HomeWork_12
```

В HomeWork_12 консольный клиент ставит точку командой `x y` (числа от 0 до 1, например `0.25 0.4`).

MAUI-клиент (Windows). Один раз установите workload и запустите приложение:

```bash
dotnet workload install maui-windows
dotnet run --project DotAndGame/DotAndGame.csproj -f net10.0-windows10.0.19041.0
```

Можно запускать несколько экземпляров приложения вместе с консольными клиентами. Адрес сервера задан константами `ServerHost` и `ServerPort` в `MainPage.xaml.cs` (`127.0.0.1:8888`; для Android-эмулятора нужен `10.0.2.2`).
