# Вариант №2. Учёт ошибок ПО

## Запуск

```bash
cd ORISServer
dotnet run
```

Сервер: http://127.0.0.1:8888/bugs

Остановка: ввести `stop` в консоли.

## Тесты

```bash
cd ORISServer.Tests
dotnet test
```

## Маршруты

- `GET /bugs` — список (фильтр `?severity=low|medium|critical`)
- `GET /bugs/details?id=N` — подробности
- `POST /bugs/create` — создание (форма)
- `PUT /bugs/update?id=N` — изменение

При старте создаются три тестовые ошибки.
