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

Для Unity Personal в облачном GameCI workflow используем лицензию, созданную Unity Hub на компьютере владельца аккаунта. Одного входа по email и паролю оказалось недостаточно: Unity Licensing Client вернул `Found 0 entitlement groups and 0 free entitlements` для `com.unity.editor.headless`.

1. Установи Unity Hub и войди в тот же Unity account, для которого созданы GitHub secrets.
2. В Unity Hub открой **Settings/Preferences → Licenses → Add license → Get a free Personal license**. Если Personal уже отображается, всё равно проверь, что лицензия действительно активирована через Hub.
3. На Windows файл обычно находится здесь: `C:\ProgramData\Unity\Unity_lic.ulf`.
4. Открой файл обычным текстовым редактором и скопируй всё его содержимое.
5. В GitHub открой **Settings → Secrets and variables → Actions → New repository secret** и создай:
   - `UNITY_LICENSE` — полное содержимое `Unity_lic.ulf`;
   - `UNITY_EMAIL` — email Unity account (уже настроен);
   - `UNITY_PASSWORD` — пароль Unity account (уже настроен).

Не отправляй лицензию или пароль в чат и не добавляй их в Git. Храни лицензию только в GitHub Actions secret. После копирования лицензии выйди из Unity Hub, чтобы освободить Personal seat для облачного runner. Workflow передаёт все три secrets в `game-ci/unity-builder@v6`.

### Важно о входе в Unity Hub

Unity Personal seat может быть занят локальной сессией Unity Hub. Если облачный запуск сообщит, что нет свободного Personal seat, выйди из Unity Hub перед запуском workflow. После завершения облачной проверки можно войти обратно. GameCI должен возвращать временно полученный seat по завершении job; при аварийном завершении seat может потребовать освобождения через Unity ID Portal.

### Ограничения аккаунта

Автоматическая активация требует, чтобы Unity принимала вход без интерактивного подтверждения. Если на аккаунте включена двухфакторная аутентификация, социальный вход без отдельного пароля или Unity запрашивает подтверждение нового устройства, headless CI может не пройти авторизацию. В таком случае workflow покажет конкретную ошибку активации; не отключай защиту аккаунта вслепую и не передавай пароль в чат.

## Запуск

Workflow можно запустить вручную через **Actions → Cloud Unity Editor Validation → Run workflow**. Также он автоматически запускается при каждом push в ветку `main`. Это позволяет проверять Unity Editor после каждого изменения проекта. Для запуска используются repository secrets `UNITY_EMAIL` и `UNITY_PASSWORD`.

## Ограничения текущего состояния репозитория

На момент добавления pipeline в репозитории есть версия Unity и InputManager, но отсутствуют стандартный `ProjectSettings.asset`, `EditorBuildSettings.asset` и сохранённые Unity-сцены. Поэтому первый запуск нужен в том числе для того, чтобы увидеть, как Unity 6000.6.12f1 открывает текущую структуру. Отсутствие сцены не маскируется под успешную игровую сборку.

GameCI использует сторонние GitHub Actions; документация: https://game.ci/docs/github/activation/ и https://game.ci/docs/github/builder/
