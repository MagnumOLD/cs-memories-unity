# Облачный запуск Unity Editor

Этот pipeline запускает настоящий Unity Editor в Batch Mode на GitHub Actions через GameCI. Это не статическая проверка C# и не имитация Unity.

## Что выполняет workflow

1. Получает репозиторий и исходные ресурсы.
2. Запускает Unity **6000.6.12f1** на облачном runner.
3. Даёт Unity разрешить пакеты, импортировать ресурсы и скомпилировать скрипты.
4. Вызывает `CSMCloudUnityValidation.Run` после запуска Editor.
5. Сохраняет отчёт `unity-editor-validation.json` как GitHub Actions artifact.

Текущая проверка не объявляет игру собранной: в репозитории пока нет production-сцены. Она подтверждает только реальный запуск Editor, импорт и компиляцию. Следующий шаг после успешного запуска — устранение обнаруженных проблем, подготовка сцены и отдельная Windows-сборка.

## Однократная настройка Unity Personal для GitHub Actions

Для актуального GameCI CLI Unity Personal можно активировать непосредственно на облачном runner через Unity account. В этом режиме **не нужен файл `Unity_lic.ulf` и не нужен `UnityEntitlementLicense.xml`**. Workflow использует только два GitHub Actions secrets:

1. Открой GitHub: **Settings → Secrets and variables → Actions → New repository secret**.
2. Добавь:
   - `UNITY_EMAIL` — email Unity account;
   - `UNITY_PASSWORD` — пароль Unity account.

Не добавляй лицензионные файлы в репозиторий и не отправляй пароль или файлы лицензии в чат. Workflow использует `game-ci/unity-builder@v6`, который устанавливает актуальный GameCI CLI; CLI выбирает Personal activation автоматически, когда заданы email и пароль, но не заданы `UNITY_LICENSE` или `UNITY_SERIAL`.

### Важно о входе в Unity Hub

Unity Personal seat может быть занят локальной сессией Unity Hub. Если облачный запуск сообщит, что нет свободного Personal seat, выйди из Unity Hub перед запуском workflow. После завершения облачной проверки можно войти обратно. GameCI должен возвращать временно полученный seat по завершении job; при аварийном завершении seat может потребовать освобождения через Unity ID Portal.

### Ограничения аккаунта

Автоматическая активация требует, чтобы Unity принимала вход без интерактивного подтверждения. Если на аккаунте включена двухфакторная аутентификация, социальный вход без отдельного пароля или Unity запрашивает подтверждение нового устройства, headless CI может не пройти авторизацию. В таком случае workflow покажет конкретную ошибку активации; не отключай защиту аккаунта вслепую и не передавай пароль в чат.

## Запуск

Workflow можно запустить вручную через **Actions → Cloud Unity Editor Validation → Run workflow**. Также он автоматически запускается при каждом push в ветку `main`. Это позволяет проверять Unity Editor после каждого изменения проекта. Для запуска используются repository secrets `UNITY_EMAIL` и `UNITY_PASSWORD`.

## Ограничения текущего состояния репозитория

На момент добавления pipeline в репозитории есть версия Unity и InputManager, но отсутствуют стандартный `ProjectSettings.asset`, `EditorBuildSettings.asset` и сохранённые Unity-сцены. Поэтому первый запуск нужен в том числе для того, чтобы увидеть, как Unity 6000.6.12f1 открывает текущую структуру. Отсутствие сцены не маскируется под успешную игровую сборку.

GameCI использует сторонние GitHub Actions; документация: https://game.ci/docs/github/activation/ и https://game.ci/docs/github/builder/
