using System;
using System.IO;

namespace TMPLab2
{
    /// <summary>
    /// Reads the fixed 19-byte header written by every VirtualArray implementation:
    ///   [0-1]  'V' 'M'
    ///   [2-9]  array size (int64)
    ///   [10]   type char ('I' | 'C' | 'V')
    ///   [11-18] page count (int64)
    /// </summary>
    public class SwapFileHeader
    {
        public long ArraySize  { get; private set; }
        public char ArrayType  { get; private set; }
        public long PageCount  { get; private set; }

        private SwapFileHeader() { }

        public static SwapFileHeader ReadFrom(FileStream fs)
        {
            fs.Seek(0, SeekOrigin.Begin);

            if (fs.ReadByte() != 'V' || fs.ReadByte() != 'M')
                throw new Exception("Неверная сигнатура файла (ожидается VM)");

            byte[] buf = new byte[8];

            fs.Read(buf, 0, 8);
            long size = BitConverter.ToInt64(buf, 0);

            int typeByte = fs.ReadByte();
            if (typeByte < 0)
                throw new Exception("Неожиданный конец файла при чтении типа");

            fs.Read(buf, 0, 8);
            long pages = BitConverter.ToInt64(buf, 0);

            return new SwapFileHeader
            {
                ArraySize = size,
                ArrayType = (char)typeByte,
                PageCount = pages
            };
        }
    }
}
