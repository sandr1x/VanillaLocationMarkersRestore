using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace VanillaLocationMarkersRestore.Core
{
    public class MarkerStats
    {
        public bool FoundFModelMarker { get; set; }
        public uint TotalCount { get; set; }
        public int MatchesCount { get; set; }
        public int HiddenCount { get; set; }
        public int DefaultCount { get; set; }
        public int DiscoveredCount { get; set; }
        public int DiscoveredLocationCount { get; set; }
        public int DiscoveredOtherCount { get; set; }
        public int ExploredCount { get; set; }
        public int BlockStart { get; set; }
        public int BlockEnd { get; set; }
    }

    public class SaveOperationResult
    {
        public bool Success { get; set; }
        public bool Modified { get; set; }
        public bool CrcWarning { get; set; }
        public uint ExpectedCrc { get; set; }
        public uint ActualCrc { get; set; }
        public MarkerStats Stats { get; set; }
        public int ReplacedCount { get; set; }
        public string BackupPath { get; set; }
        public long FinalSizeBytes { get; set; }
        public string ErrorMessage { get; set; }
    }

    public static class SaveCleanerService
    {
        private static readonly byte[] MarkerHeader = Encoding.ASCII.GetBytes("struct FModelMarker");
        private static readonly byte[] SquadHeader = Encoding.ASCII.GetBytes("struct FModelSquad");

        public static string GetDefaultSavesDirectory()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Stalker2\Saved\STEAM\SaveGames\Data");
        }

        public static List<FileInfo> ListSaveFiles(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                return new List<FileInfo>();
            }

            DirectoryInfo di = new DirectoryInfo(directory);
            return di.GetFiles("*.sav", SearchOption.TopDirectoryOnly)
                     .OrderByDescending(delegate(FileInfo f) { return f.LastWriteTime; })
                     .ToList();
        }

        public static byte[] DecompressSave(
            OodleNative oodle,
            string savePath,
            out bool crcWarning,
            out uint expectedCrc,
            out uint actualCrc)
        {
            if (oodle == null)
            {
                throw new ArgumentNullException("oodle");
            }

            byte[] raw = File.ReadAllBytes(savePath);
            if (raw.Length < 8)
            {
                throw new InvalidDataException("Файл сохранения повреждён или слишком мал: " + savePath);
            }

            uint uncompSize = BitConverter.ToUInt32(raw, 0);
            expectedCrc = BitConverter.ToUInt32(raw, raw.Length - 4);
            actualCrc = Crc32.Compute(raw, 0, raw.Length - 4);
            crcWarning = (expectedCrc != actualCrc);

            int payloadLen = raw.Length - 8;
            byte[] compPayload = new byte[payloadLen];
            Buffer.BlockCopy(raw, 4, compPayload, 0, payloadLen);

            if (uncompSize > int.MaxValue)
            {
                throw new InvalidDataException("Недопустимый размер распакованного буфера: " + uncompSize);
            }

            return oodle.Decompress(compPayload, (int)uncompSize);
        }

        public static byte[] BuildSignedSave(OodleNative oodle, byte[] decompressedData)
        {
            byte[] comp = oodle.Compress(decompressedData);
            oodle.VerifyCompressed(comp, decompressedData);

            byte[] output = new byte[4 + comp.Length + 4];
            byte[] sizeBytes = BitConverter.GetBytes((uint)decompressedData.Length);
            Buffer.BlockCopy(sizeBytes, 0, output, 0, 4);
            Buffer.BlockCopy(comp, 0, output, 4, comp.Length);

            uint crc = Crc32.Compute(output, 0, 4 + comp.Length);
            byte[] crcBytes = BitConverter.GetBytes(crc);
            Buffer.BlockCopy(crcBytes, 0, output, 4 + comp.Length, 4);

            return output;
        }

        public static MarkerStats AnalyzeMarkers(byte[] data)
        {
            MarkerStats stats = new MarkerStats();
            int pos = IndexOfSequence(data, MarkerHeader, 0);
            if (pos < 0 || pos + MarkerHeader.Length + 4 > data.Length)
            {
                stats.FoundFModelMarker = false;
                return stats;
            }

            int p = pos + MarkerHeader.Length;
            uint cnt = BitConverter.ToUInt32(data, p);
            p += 4;

            int endBlock = IndexOfSequence(data, SquadHeader, pos);
            if (endBlock < 0)
            {
                long estimated = (long)p + ((long)cnt * 45L);
                endBlock = (int)Math.Min(data.Length, estimated);
            }

            stats.FoundFModelMarker = true;
            stats.TotalCount = cnt;
            stats.BlockStart = p;
            stats.BlockEnd = endBlock;

            int i = p;
            int limit = endBlock - 8;
            while (i <= limit)
            {
                if (IsMarkerStatePattern(data, i))
                {
                    byte state = data[i];
                    stats.MatchesCount++;
                    switch (state)
                    {
                        case 0: stats.HiddenCount++; break;
                        case 1: stats.DefaultCount++; break;
                        case 2:
                            stats.DiscoveredCount++;
                            if (IsLocationMarker(data, i, p))
                            {
                                stats.DiscoveredLocationCount++;
                            }
                            else
                            {
                                stats.DiscoveredOtherCount++;
                            }
                            break;
                        case 3: stats.ExploredCount++; break;
                    }
                    i += 8;
                }
                else
                {
                    i++;
                }
            }

            return stats;
        }

        public static SaveOperationResult ProcessSave(OodleNative oodle, string savePath, bool dryRun)
        {
            return ProcessSave(oodle, savePath, dryRun, true);
        }

        public static SaveOperationResult ProcessSave(OodleNative oodle, string savePath, bool dryRun, bool locationsOnly)
        {
            SaveOperationResult result = new SaveOperationResult();
            try
            {
                bool crcWarning;
                uint expectedCrc;
                uint actualCrc;
                byte[] data = DecompressSave(oodle, savePath, out crcWarning, out expectedCrc, out actualCrc);

                result.CrcWarning = crcWarning;
                result.ExpectedCrc = expectedCrc;
                result.ActualCrc = actualCrc;

                MarkerStats stats = AnalyzeMarkers(data);
                result.Stats = stats;

                if (!stats.FoundFModelMarker)
                {
                    result.Success = false;
                    result.ErrorMessage = "FModelMarker structure not found in save file.";
                    return result;
                }

                int targetCount = locationsOnly ? stats.DiscoveredLocationCount : stats.DiscoveredCount;
                if (targetCount == 0 || dryRun)
                {
                    result.Success = true;
                    result.Modified = false;
                    return result;
                }

                // Backup before overwriting
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string backupPath = savePath + ".bak_" + timestamp;
                File.Copy(savePath, backupPath, false);
                result.BackupPath = backupPath;

                // In-place replacement: only 0x02 (Discovered '?') -> 0x01 (Default)
                int replaced = 0;
                int i = stats.BlockStart;
                int limit = stats.BlockEnd - 8;
                while (i <= limit)
                {
                    if (IsMarkerStatePattern(data, i))
                    {
                        if (data[i] == 0x02 && (!locationsOnly || IsLocationMarker(data, i, stats.BlockStart)))
                        {
                            data[i] = 0x01;
                            replaced++;
                        }
                        i += 8;
                    }
                    else
                    {
                        i++;
                    }
                }

                result.ReplacedCount = replaced;

                byte[] compressedBytes = BuildSignedSave(oodle, data);
                File.WriteAllBytes(savePath, compressedBytes);

                result.Success = true;
                result.Modified = true;
                result.FinalSizeBytes = compressedBytes.LongLength;
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }

        private static bool IsLocationMarker(byte[] data, int stateIndex, int blockStart)
        {
            if (stateIndex < blockStart + 8)
            {
                return true;
            }
            if (data[stateIndex - 7] != 0x01 ||
                data[stateIndex - 6] != 0x00 ||
                data[stateIndex - 5] != 0x00 ||
                data[stateIndex - 4] != 0x00)
            {
                return true;
            }
            byte mtype = data[stateIndex - 8];
            return mtype == 25 || mtype == 13 || mtype == 4 || mtype == 17 || mtype == 24;
        }

        private static bool IsMarkerStatePattern(byte[] data, int index)
        {
            byte st = data[index];
            return st <= 0x03 &&
                   data[index + 1] == 0x00 &&
                   data[index + 2] == 0x00 &&
                   data[index + 3] == 0x00 &&
                   data[index + 4] == 0x00 &&
                   data[index + 5] == 0x00 &&
                   data[index + 6] == 0x00 &&
                   data[index + 7] == 0x01;
        }

        private static int IndexOfSequence(byte[] buffer, byte[] pattern, int startIndex)
        {
            int limit = buffer.Length - pattern.Length;
            for (int i = startIndex; i <= limit; i++)
            {
                bool match = true;
                for (int j = 0; j < pattern.Length; j++)
                {
                    if (buffer[i + j] != pattern[j])
                    {
                        match = false;
                        break;
                    }
                }
                if (match)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
