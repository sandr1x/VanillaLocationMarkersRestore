using System;

namespace VanillaLocationMarkersRestore.Core
{
    /// <summary>
    /// IEEE 802.3 CRC32 (полином 0xEDB88320, seed = 0).
    /// Совпадает с zlib.crc32(data) &amp; 0xFFFFFFFF в Python.
    /// </summary>
    public static class Crc32
    {
        private const uint Polynomial = 0xEDB88320u;
        private static readonly uint[] Table = BuildTable();

        private static uint[] BuildTable()
        {
            uint[] table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                {
                    if ((c & 1u) != 0u)
                    {
                        c = Polynomial ^ (c >> 1);
                    }
                    else
                    {
                        c = c >> 1;
                    }
                }
                table[i] = c;
            }
            return table;
        }

        public static uint Compute(byte[] buffer, int offset, int count)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException("buffer");
            }
            if (offset < 0 || count < 0 || offset + count > buffer.Length)
            {
                throw new ArgumentOutOfRangeException("count");
            }

            uint crc = 0xFFFFFFFFu;
            int end = offset + count;
            for (int i = offset; i < end; i++)
            {
                byte index = (byte)((crc ^ buffer[i]) & 0xFFu);
                crc = Table[index] ^ (crc >> 8);
            }
            return crc ^ 0xFFFFFFFFu;
        }

        public static uint Compute(byte[] buffer)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException("buffer");
            }
            return Compute(buffer, 0, buffer.Length);
        }
    }
}
