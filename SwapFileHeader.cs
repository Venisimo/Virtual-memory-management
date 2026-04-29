using System;
using System.IO;

namespace TMPLab2
{
    /// <summary>
    /// Читает фиксированные 11 байт в заголовке в каждом виртуальном массиве:
    ///   [0-1]  'V' 'M'
    ///   [2-9]  array size (int64)
    ///   [10]   type char ('I' | 'C' | 'V')
    /// </summary>
    public class SwapFileHeader
    {
        public long ArraySize  { get; private set; }
        public char ArrayType  { get; private set; }
        public int StringLen { get; private set; }

        private SwapFileHeader() { }

        public static SwapFileHeader ReadFrom(FileStream fs)
        {
            fs.Seek(0, SeekOrigin.Begin);

            if (fs.ReadByte() != 'V' || fs.ReadByte() != 'M')
            { 
                throw new Exception("Неверная сигнатура файла (ожидается VM)");
            }
                
            byte[] buf = new byte[8];

            fs.Read(buf, 0, 8);
            long size = BitConverter.ToInt64(buf, 0);

            int typeByte = fs.ReadByte();
            if (typeByte < 0)
            { 
                throw new Exception("Неожиданный конец файла при чтении типа");
            }

            fs.Read(buf, 0, 4);

            int len = BitConverter.ToInt32(buf, 0);

            return new SwapFileHeader
            {
                ArraySize = size,
                ArrayType = (char)typeByte,
                StringLen = len
            };
        }
    }
}
