using System;
using System.IO;
using System.Runtime.InteropServices;

namespace VanillaLocationMarkersRestore.Core
{
    public sealed class OodleNative : IDisposable
    {
        private const int OodleCompressorKraken = 8;
        private const int OodleCompressionLevelOptimal = 4;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeLibrary(IntPtr hModule);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate long OodleLZ_DecompressDelegate(
            byte[] compBuf, long compBufSize,
            byte[] rawBuf, long rawLen,
            int fuzzSafe, int checkCRC, int verbosity,
            IntPtr decBufBase, long decBufSize,
            IntPtr fpCallback, IntPtr callbackUserData,
            IntPtr decoderMemory, long decoderMemorySize,
            int threadPhase);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate long OodleLZ_CompressDelegate(
            int compressor, byte[] rawBuf, long rawLen,
            byte[] compBuf, int level,
            IntPtr pOptions, IntPtr dictionaryBase, IntPtr lrm,
            IntPtr scratchMem, long scratchSize);

        private IntPtr _moduleHandle;
        private OodleLZ_DecompressDelegate _decompress;
        private OodleLZ_CompressDelegate _compress;
        private string _dllPath;

        public string DllPath
        {
            get { return _dllPath; }
        }

        public bool IsLoaded
        {
            get { return _moduleHandle != IntPtr.Zero && _decompress != null && _compress != null; }
        }

        public void Load(string dllPath)
        {
            if (string.IsNullOrWhiteSpace(dllPath))
            {
                throw new ArgumentException("Путь к oo2core_*.dll не задан.", "dllPath");
            }
            if (!File.Exists(dllPath))
            {
                throw new FileNotFoundException("Файл библиотеки Oodle не найден: " + dllPath, dllPath);
            }

            Unload();

            IntPtr handle = LoadLibrary(dllPath);
            if (handle == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                if (err == 193)
                {
                    throw new InvalidOperationException(
                        string.Format("Не удалось загрузить '{0}': несовпадение разрядности (требуется 64-битная DLL).", Path.GetFileName(dllPath)));
                }
                throw new InvalidOperationException(
                    string.Format("Ошибка LoadLibrary для '{0}' (код Win32: {1}).", dllPath, err));
            }

            IntPtr pDecompress = GetProcAddress(handle, "OodleLZ_Decompress");
            IntPtr pCompress = GetProcAddress(handle, "OodleLZ_Compress");

            if (pDecompress == IntPtr.Zero || pCompress == IntPtr.Zero)
            {
                FreeLibrary(handle);
                throw new InvalidOperationException(
                    string.Format("В библиотеке '{0}' отсутствуют экспорты OodleLZ_Decompress / OodleLZ_Compress.", Path.GetFileName(dllPath)));
            }

            _moduleHandle = handle;
            _decompress = (OodleLZ_DecompressDelegate)Marshal.GetDelegateForFunctionPointer(pDecompress, typeof(OodleLZ_DecompressDelegate));
            _compress = (OodleLZ_CompressDelegate)Marshal.GetDelegateForFunctionPointer(pCompress, typeof(OodleLZ_CompressDelegate));
            _dllPath = dllPath;
        }

        public byte[] Decompress(byte[] compBuf, int uncompSize)
        {
            EnsureLoaded();
            if (compBuf == null)
            {
                throw new ArgumentNullException("compBuf");
            }
            if (uncompSize <= 0)
            {
                throw new ArgumentOutOfRangeException("uncompSize");
            }

            byte[] rawBuf = new byte[uncompSize];
            long res = _decompress(
                compBuf, compBuf.LongLength,
                rawBuf, uncompSize,
                1, 0, 0,
                IntPtr.Zero, 0,
                IntPtr.Zero, IntPtr.Zero,
                IntPtr.Zero, 0,
                0);

            if (res != uncompSize)
            {
                throw new InvalidDataException(
                    string.Format("Ошибка декомпрессии Oodle: получено {0} байт вместо {1}.", res, uncompSize));
            }

            return rawBuf;
        }

        public byte[] Compress(byte[] rawBuf)
        {
            EnsureLoaded();
            if (rawBuf == null)
            {
                throw new ArgumentNullException("rawBuf");
            }

            int uncompSize = rawBuf.Length;
            byte[] compBuf = new byte[uncompSize + 65536];

            long compLen = _compress(
                OodleCompressorKraken,
                rawBuf,
                uncompSize,
                compBuf,
                OodleCompressionLevelOptimal,
                IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
                IntPtr.Zero, 0);

            if (compLen <= 0)
            {
                throw new InvalidOperationException("Ошибка компрессии Oodle (возвращён размер <= 0).");
            }

            byte[] result = new byte[compLen];
            Buffer.BlockCopy(compBuf, 0, result, 0, (int)compLen);
            return result;
        }

        public void VerifyCompressed(byte[] compBuf, byte[] expectedRaw)
        {
            EnsureLoaded();
            if (compBuf == null)
            {
                throw new ArgumentNullException("compBuf");
            }
            if (expectedRaw == null)
            {
                throw new ArgumentNullException("expectedRaw");
            }

            byte[] verify = Decompress(compBuf, expectedRaw.Length);
            if (verify.Length != expectedRaw.Length)
            {
                throw new InvalidDataException("Верификация сжатых данных не прошла: различается длина.");
            }
            for (int i = 0; i < expectedRaw.Length; i++)
            {
                if (verify[i] != expectedRaw[i])
                {
                    throw new InvalidDataException(
                        string.Format("Верификация сжатых данных не прошла: расхождение по смещению 0x{0:X}.", i));
                }
            }
        }

        private void EnsureLoaded()
        {
            if (!IsLoaded)
            {
                throw new InvalidOperationException("Библиотека oo2core_*.dll не загружена.");
            }
        }

        public void Unload()
        {
            if (_moduleHandle != IntPtr.Zero)
            {
                FreeLibrary(_moduleHandle);
                _moduleHandle = IntPtr.Zero;
            }
            _decompress = null;
            _compress = null;
            _dllPath = null;
        }

        public void Dispose()
        {
            Unload();
            GC.SuppressFinalize(this);
        }

        ~OodleNative()
        {
            Unload();
        }
    }
}
