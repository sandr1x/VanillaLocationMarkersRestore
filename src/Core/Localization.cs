using System.Collections.Generic;

namespace VanillaLocationMarkersRestore.Core
{
    public enum AppLanguage
    {
        En,
        Ru
    }

    public static class Loc
    {
        private static AppLanguage _current = AppLanguage.En;

        public static AppLanguage Current
        {
            get { return _current; }
            set { _current = value; }
        }

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "WindowTitle", "Vanilla Location Markers Restore — S.T.A.L.K.E.R. 2" },
            { "HeaderSubtitle", "S.T.A.L.K.E.R. 2 Save Cleaner  •  Reset '?' (Discovered) while keeping Explored" },
            { "OodleSearching", "Searching oo2core_*.dll..." },
            { "OodleNotFound", "oo2core_*.dll not found" },
            { "OodleLoadError", "DLL load error" },
            { "BtnSelectOodle", "Select oo2core…" },
            { "LblSavesFolder", "Saves folder:" },
            { "BtnBrowse", "Browse…" },
            { "BtnRefresh", "Refresh" },
            { "ColDate", "Date" },
            { "ColFile", "File (GUID)" },
            { "ColSize", "Size" },
            { "ColStatus", "Status" },
            { "StatsTitle", "SAVE STATISTICS" },
            { "StatTotalLabel", "Total (FModelMarker)" },
            { "StatExploredLabel", "Explored (3) — kept" },
            { "StatLocationsLabel", "Locations '?' (2) — reset" },
            { "StatOtherLabel", "Stashes / Other (2) — kept" },
            { "StatDefaultLabel", "Default (1)" },
            { "StatHiddenLabel", "Hidden (0)" },
            { "StatsBackupNote", "Creates .bak_yyyyMMdd_HHmmss before overwriting." },
            { "ChkLocationsOnly", "Locations / POIs only (preserve stashes & other markers)" },
            { "BtnAnalyze", "Analyze (Dry Run)" },
            { "BtnCleanSelected", "Clean Selected" },
            { "BtnCleanAll", "Clean ALL" },
            { "BtnOpenFolder", "Open Saves Folder" },
            { "StatusPending", "Pending" },
            { "StatusAnalyzing", "Analyzing..." },
            { "StatusCleaning", "Cleaning..." },
            { "StatusDone", "Done" },
            { "StatusNothing", "Nothing to clean" },
            { "StatusError", "Error" },
            { "DlgOodleTitle", "Select oo2core_7_win64.dll or oo2core_9_win64.dll" },
            { "DlgOodleFilter", "Oodle DLL (oo2core*.dll)|oo2core*.dll|All libraries (*.dll)|*.dll" },
            { "DlgOodleErrTitle", "Failed to load oo2core_*.dll" },
            { "DlgFolderDesc", "Select S.T.A.L.K.E.R. 2 saves folder (*.sav)" },
            { "DlgFolderMissingTitle", "Error" },
            { "DlgFolderMissingMsg", "Folder does not exist:\n{0}" },
            { "DlgInfoTitle", "Notice" },
            { "DlgSelectSaveMsg", "Select at least one save file." },
            { "DlgListEmptyMsg", "Save list is empty." },
            { "DlgCleanAllTitle", "Confirm batch cleaning" },
            { "DlgCleanAllMsg", "Are you sure you want to clean ALL saves in the list ({0})?\nA .bak backup will be created before modifying each file." },
            { "TooltipSelectAll", "Select / deselect all saves" },
            { "DlgOodleNotLoadedTitle", "Oodle not loaded" },
            { "DlgOodleNotLoadedMsg", "Please select oo2core_7_win64.dll or oo2core_9_win64.dll first." },
            { "LogStarted", "Vanilla Location Markers Restore (S.T.A.L.K.E.R. 2 Save Cleaner) started." },
            { "LogOodleNotFound", "[!] oo2core_7_win64.dll / oo2core_9_win64.dll not found automatically." },
            { "LogOodleHint", "    Click 'Select oo2core…' or place the DLL next to the .exe." },
            { "LogOodleLoaded", "[+] Loaded Oodle DLL: {0}" },
            { "LogOodleError", "[-] Failed to load oo2core: {0}" },
            { "LogFoundSaves", "[+] Found {0} save file(s) in {1}" },
            { "LogNoSaves", "[!] No *.sav files found in: {0}" },
            { "LogBatchStartDry", "=== Analyze (Dry Run): {0} file(s) ===" },
            { "LogBatchStartClean", "=== Clean: {0} file(s) ===" },
            { "LogBatchDone", "=== Operation completed ===" },
            { "LogCrcWarn", "    [!] CRC32 mismatch in {0}: 0x{1:X8} != 0x{2:X8}" },
            { "LogFileError", "[-] {0}: {1}" },
            { "LogNothing", "[*] {0}: Explored={1}, Loc(?)={2}, Other(2)={3} — nothing to clean." },
            { "LogDryRun", "[DRY RUN] {0}: Total={1}, Explored={2}, Loc(?)={3}, Other(2)={4}, Default={5}, Hidden={6}" },
            { "LogCleaned", "[+] {0}: reset {1} marker(s) '?' -> Default(1). Backup: {2}" }
        };

        private static readonly Dictionary<string, string> Ru = new Dictionary<string, string>
        {
            { "WindowTitle", "Vanilla Location Markers Restore — S.T.A.L.K.E.R. 2" },
            { "HeaderSubtitle", "S.T.A.L.K.E.R. 2 Save Cleaner  •  Очистка '?' (Discovered) с сохранением Explored" },
            { "OodleSearching", "Поиск oo2core_*.dll..." },
            { "OodleNotFound", "oo2core_*.dll не найдена" },
            { "OodleLoadError", "Ошибка загрузки DLL" },
            { "BtnSelectOodle", "Указать oo2core…" },
            { "LblSavesFolder", "Папка сохранений:" },
            { "BtnBrowse", "Обзор…" },
            { "BtnRefresh", "Обновить" },
            { "ColDate", "Дата" },
            { "ColFile", "Файл (GUID)" },
            { "ColSize", "Размер" },
            { "ColStatus", "Статус" },
            { "StatsTitle", "СТАТИСТИКА СЕЙВА" },
            { "StatTotalLabel", "Всего (FModelMarker)" },
            { "StatExploredLabel", "Explored (3) — сохраняются" },
            { "StatLocationsLabel", "Локации '?' (2) — сброс" },
            { "StatOtherLabel", "Тайники / прочие (2) — сохр." },
            { "StatDefaultLabel", "Default (1)" },
            { "StatHiddenLabel", "Hidden (0)" },
            { "StatsBackupNote", "Перед перезаписью создаётся .bak_yyyyMMdd_HHmmss" },
            { "ChkLocationsOnly", "Только локации / POI (сохранить тайники и прочие метки)" },
            { "BtnAnalyze", "Анализ (Dry Run)" },
            { "BtnCleanSelected", "Очистить выбранное" },
            { "BtnCleanAll", "Очистить ВСЕ" },
            { "BtnOpenFolder", "Открыть папку сейвов" },
            { "StatusPending", "Ожидает" },
            { "StatusAnalyzing", "Анализ..." },
            { "StatusCleaning", "Обработка..." },
            { "StatusDone", "Готово" },
            { "StatusNothing", "Очищать нечего" },
            { "StatusError", "Ошибка" },
            { "DlgOodleTitle", "Выберите библиотеку oo2core_7_win64.dll или oo2core_9_win64.dll" },
            { "DlgOodleFilter", "Oodle DLL (oo2core*.dll)|oo2core*.dll|Все библиотеки (*.dll)|*.dll" },
            { "DlgOodleErrTitle", "Ошибка загрузки oo2core_*.dll" },
            { "DlgFolderDesc", "Выберите папку с сохранениями S.T.A.L.K.E.R. 2 (*.sav)" },
            { "DlgFolderMissingTitle", "Ошибка" },
            { "DlgFolderMissingMsg", "Папка не существует:\n{0}" },
            { "DlgInfoTitle", "Внимание" },
            { "DlgSelectSaveMsg", "Выберите хотя бы одно сохранение." },
            { "DlgListEmptyMsg", "Список сохранений пуст." },
            { "DlgCleanAllTitle", "Подтверждение пакетной очистки" },
            { "DlgCleanAllMsg", "Вы уверены, что хотите очистить ВСЕ сохранения в списке ({0} шт.)?\nПеред изменением каждого файла будет создана резервная копия .bak." },
            { "TooltipSelectAll", "Выбрать / снять выбор со всех сохранений" },
            { "DlgOodleNotLoadedTitle", "Oodle не загружена" },
            { "DlgOodleNotLoadedMsg", "Сначала укажите библиотеку oo2core_7_win64.dll или oo2core_9_win64.dll." },
            { "LogStarted", "Vanilla Location Markers Restore (S.T.A.L.K.E.R. 2 Save Cleaner) запущен." },
            { "LogOodleNotFound", "[!] Библиотека oo2core_7_win64.dll / oo2core_9_win64.dll не найдена автоматически." },
            { "LogOodleHint", "    Нажмите «Указать oo2core…» или положите DLL рядом с .exe." },
            { "LogOodleLoaded", "[+] Загружена Oodle DLL: {0}" },
            { "LogOodleError", "[-] Ошибка загрузки oo2core: {0}" },
            { "LogFoundSaves", "[+] Найдено сохранений: {0} в {1}" },
            { "LogNoSaves", "[!] Файлы *.sav не найдены в: {0}" },
            { "LogBatchStartDry", "=== Анализ (Dry Run): {0} файл(ов) ===" },
            { "LogBatchStartClean", "=== Очистка: {0} файл(ов) ===" },
            { "LogBatchDone", "=== Операция завершена ===" },
            { "LogCrcWarn", "    [!] Предупреждение CRC32 в {0}: 0x{1:X8} != 0x{2:X8}" },
            { "LogFileError", "[-] {0}: {1}" },
            { "LogNothing", "[*] {0}: Explored={1}, Лок.(?)={2}, Прочие(2)={3} — очистка не требуется." },
            { "LogDryRun", "[DRY RUN] {0}: Всего={1}, Explored={2}, Лок.(?)={3}, Прочие(2)={4}, Default={5}, Hidden={6}" },
            { "LogCleaned", "[+] {0}: сброшено {1} маркеров '?' -> Default(1). Бэкап: {2}" }
        };

        public static string Get(string key)
        {
            Dictionary<string, string> dict = (_current == AppLanguage.Ru) ? Ru : En;
            string value;
            if (dict.TryGetValue(key, out value))
            {
                return value;
            }
            return key;
        }

        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }
    }
}
