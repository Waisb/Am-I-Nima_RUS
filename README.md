# Am I Nima — русский перевод

Неофициальный перевод диалогов, вариантов ответа, слов и интерфейса для Steam на Windows.

**Версия игры** 1.0.24, сборка 27469930.

## Установка

1. Закройте игру. Скачайте архив `AmINima-RU-*.zip` из раздела **Releases** и распакуйте его.
2. Запустите `AmINima-RU.exe`. Если установщик не нашёл игру, нажмите **Обзор** и выберите `Am I Nima.exe`.
3. Нажмите **Установить** и запустите игру через Steam.

## Удаление и обновление

Закройте игру, откройте установщик и нажмите **Удалить**. Если обновляете перевод, сделайте это в новой версии установщика, затем нажмите **Установить**.

Не удаляйте `Am I Nima_Data\NimaRU.Backup`, пока перевод установлен. Там хранятся оригиналы файлов игры. Сохранения остаются на месте.

## Сборка из исходников

Понадобятся Windows x64, Windows PowerShell, .NET Framework 4.8 с `csc.exe`, Python 3.11–3.13 и установленная игра указанной сборки.

Откройте PowerShell в корне проекта. В первой строке укажите папку с `Am I Nima.exe`.

```powershell
$game = "D:\SteamLibrary\steamapps\common\Am I Nima"
python -m venv work\env
.\work\env\Scripts\python.exe -m pip install -r requirements.txt
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1 -Game $game
```

Если проект и папка `Am I Nima` лежат рядом, параметр `-Game` можно опустить.


<details>
<summary>Правка перевода и тесты</summary>

Тексты лежат в [translation](translation/). При правке сохраняйте номера строк, ключи, теги и переносы `\n`. Затем повторите сборку.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Test.ps1 -Game $game
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\src\TestLayout.ps1 -Game $game
```
</details>

