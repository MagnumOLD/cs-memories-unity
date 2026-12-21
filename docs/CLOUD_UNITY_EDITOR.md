# Облачный запуск Unity Editor

Этот pipeline запускает настоящий Unity Editor в Batch Mode на GitHub Actions через GameCI. Это не статическая проверка C# и не имитация Unity.

## Что выполняет workflow

1. Получает репозиторий и исходные ресурсы.
2. Запускает Unity **6000.6.12f1** на облачном runner.
3. Даёт Unity разрешить пакеты, импортировать ресурсы и скомпилировать скрипты.
4. Вызывает `CSMCloudUnityValidation.Run` после запуска Editor.
5. Сохраняет отчёт `unity-editor-validation.json` как GitHub Actions artifact.

Текущая проверка не объявляет игру собранной: в репозитории пока нет production-сцены. Она подтверждает только реальный запуск Editor, импорт и компиляцию. Следующий шаг после успешного запуска — устранение обнаруженных проблем, подготовка сцены и отдельная Windows-сборка.

## Однократная настройка лицензии Unity Personal

GameCI требует три GitHub Actions secrets. Лицензия и учётные данные не должны попадать в репозиторий или чат.

1. В Unity Hub войти в свой Unity Personal аккаунт и создать/активировать Personal license. Unity Hub создаёт файл `Unity_lic.ulf`.
2. В GitHub открыть **Settings → Secrets and variables → Actions → New repository secret**.
3. Добавить:
   - `UNITY_LICENSE` — полное содержимое файла `Unity_lic.ulf`;
   - `UNITY_EMAIL` — email Unity account;
   - `UNITY_PASSWORD` — пароль Unity account.
4. После переноса Personal license в CI выйти из Unity Hub на локальном устройстве, чтобы вернуть Personal seat и не занимать его одновременно.

Обычно Windows-файл лицензии находится здесь:

`C:\ProgramData\Unity\Unity_lic.ulf`

Не отправляйте файл, пароль или содержимое лицензии в переписку. Если пользователь не хочет выполнять это на своём компьютере, файл лицензии можно получить на другом доверенном компьютере с Unity Hub под тем же Unity account.

## Запуск

После добавления секретов workflow запускается вручную через **Actions → Cloud Unity Editor Validation → Run workflow**. Автоматический запуск на каждый push включим после первого успешного облачного открытия проекта и проверки лицензии.

## Ограничения текущего состояния репозитория

На момент добавления pipeline в репозитории есть версия Unity и InputManager, но отсутствуют стандартный `ProjectSettings.asset`, `EditorBuildSettings.asset` и сохранённые Unity-сцены. Поэтому первый запуск нужен в том числе для того, чтобы увидеть, как Unity 6000.6.12f1 открывает текущую структуру. Отсутствие сцены не маскируется под успешную игровую сборку.

GameCI использует сторонние GitHub Actions; документация: https://game.ci/docs/github/activation/ и https://game.ci/docs/github/builder/
