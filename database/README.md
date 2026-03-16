# ObuvStoreDb

1. Откройте в SSMS файл [01_create_schema.sql](/C:/Users/Adminsha/Documents/Playground/database/01_create_schema.sql) и выполните его.
2. Запустите PowerShell-скрипт [02_import_from_xlsx.ps1](/C:/Users/Adminsha/Documents/Playground/database/02_import_from_xlsx.ps1). По умолчанию он читает исходные `xlsx` из `C:\Users\Adminsha\Desktop\2026\new`.
3. При необходимости измените строку подключения в [appsettings.json](/C:/Users/Adminsha/Documents/Playground/src/ObuvStore.WinForms/appsettings.json).
4. Запустите `WinForms`-приложение.

Импорт делает одно целевое исправление исходных данных: некорректная дата `30.02.2025` преобразуется в `2025-02-28`, чтобы заказ можно было сохранить в тип `date`.
