using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace VanillaLocationMarkersRestore.Core
{
    /// <summary>
    /// Автоматический поиск oo2core_7_win64.dll / oo2core_9_win64.dll без вшивания в сборку.
    /// </summary>
    public static class OodleLocator
    {
        private static readonly string[] PreferredNames = new string[]
        {
            "oo2core_7_win64.dll",
            "oo2core_9_win64.dll"
        };

        public static string FindOodleDll()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;

            // 1. Рядом с .exe
            string found = FindInDirectory(baseDir);
            if (found != null)
            {
                return found;
            }

            // 2. Подпапка tools\ рядом с .exe (и ..\tools\ для запуска из подпапок)
            string toolsDir = Path.Combine(baseDir, "tools");
            found = FindInDirectory(toolsDir);
            if (found != null)
            {
                return found;
            }

            try
            {
                DirectoryInfo parent = Directory.GetParent(baseDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (parent != null)
                {
                    found = FindInDirectory(Path.Combine(parent.FullName, "tools"));
                    if (found != null)
                    {
                        return found;
                    }
                }
            }
            catch
            {
            }

            // 3. Библиотеки Steam (через реестр и libraryfolders.vdf)
            foreach (string steamLib in GetSteamLibraryFolders())
            {
                string commonDir = Path.Combine(steamLib, "steamapps", "common");
                if (!Directory.Exists(commonDir))
                {
                    continue;
                }

                string[] gameDirs;
                try
                {
                    gameDirs = Directory.GetDirectories(commonDir);
                }
                catch
                {
                    continue;
                }

                foreach (string gameDir in gameDirs)
                {
                    found = FindInDirectoryRecursive(gameDir, 3);
                    if (found != null)
                    {
                        return found;
                    }
                }
            }

            // 4. %LOCALAPPDATA%\Stalker2 (если пользователь положил туда)
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(localAppData))
            {
                string stalkerLocal = Path.Combine(localAppData, "Stalker2");
                if (Directory.Exists(stalkerLocal))
                {
                    found = FindInDirectoryRecursive(stalkerLocal, 3);
                    if (found != null)
                    {
                        return found;
                    }
                }
            }

            return null;
        }

        private static string FindInDirectory(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                return null;
            }

            foreach (string name in PreferredNames)
            {
                string candidate = Path.Combine(dir, name);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            try
            {
                string[] wild = Directory.GetFiles(dir, "oo2core_*_win64.dll", SearchOption.TopDirectoryOnly);
                if (wild.Length > 0)
                {
                    return wild[0];
                }
            }
            catch
            {
            }

            return null;
        }

        private static string FindInDirectoryRecursive(string root, int maxDepth)
        {
            string direct = FindInDirectory(root);
            if (direct != null)
            {
                return direct;
            }

            if (maxDepth <= 0)
            {
                return null;
            }

            string[] subDirs;
            try
            {
                subDirs = Directory.GetDirectories(root);
            }
            catch
            {
                return null;
            }

            foreach (string sub in subDirs)
            {
                string found = FindInDirectoryRecursive(sub, maxDepth - 1);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static List<string> GetSteamLibraryFolders()
        {
            List<string> libraries = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string steamPath = GetSteamPathFromRegistry();
            if (!string.IsNullOrEmpty(steamPath) && Directory.Exists(steamPath))
            {
                if (seen.Add(steamPath))
                {
                    libraries.Add(steamPath);
                }

                string vdfPath = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdfPath))
                {
                    try
                    {
                        string content = File.ReadAllText(vdfPath);
                        Regex rx = new Regex("\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase);
                        MatchCollection matches = rx.Matches(content);
                        foreach (Match m in matches)
                        {
                            string rawPath = m.Groups[1].Value.Replace("\\\\", "\\");
                            if (!string.IsNullOrWhiteSpace(rawPath) && Directory.Exists(rawPath) && seen.Add(rawPath))
                            {
                                libraries.Add(rawPath);
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }

            return libraries;
        }

        private static string GetSteamPathFromRegistry()
        {
            string val = ReadRegistryString(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath");
            if (!string.IsNullOrEmpty(val))
            {
                return val.Replace('/', '\\');
            }

            val = ReadRegistryString(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath");
            if (!string.IsNullOrEmpty(val))
            {
                return val;
            }

            val = ReadRegistryString(Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath");
            return val;
        }

        private static string ReadRegistryString(RegistryKey hive, string subKey, string valueName)
        {
            try
            {
                using (RegistryKey key = hive.OpenSubKey(subKey))
                {
                    if (key != null)
                    {
                        object value = key.GetValue(valueName);
                        if (value != null)
                        {
                            return value.ToString();
                        }
                    }
                }
            }
            catch
            {
            }
            return null;
        }
    }
}
