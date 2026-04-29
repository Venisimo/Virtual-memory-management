using System;
using System.IO;
using System.Text;

namespace TMPLab2
{
    public class StringStorage
    {
        private FileStream _fs;
        private long _writeOffset;
        private int _maxStringLen;
        private int P_SIZE = 4;

        public StringStorage(string fileName, int maxStringLen)
        {
            bool exists = File.Exists(fileName);

            _fs = new FileStream(fileName, FileMode.OpenOrCreate, FileAccess.ReadWrite);

            _writeOffset = exists ? _fs.Length : 0;

            _maxStringLen = maxStringLen;
        }

        public int Write(string s)
        {
            byte[] data = Encoding.Unicode.GetBytes(s);
            int len = s.Length;

            if (len > _maxStringLen)
            {
                throw new ArgumentException("Превышено максимальное кол-во символов");
            }

            long address = _writeOffset;

            _fs.Seek(_writeOffset, SeekOrigin.Begin);

            _fs.Write(BitConverter.GetBytes(len), 0, P_SIZE);
            _fs.Write(data, 0, data.Length);

            _writeOffset += P_SIZE + data.Length;

            return (int)address;
        }

        public string Read(int address)
        {
            _fs.Seek(address, SeekOrigin.Begin);

            byte[] lenBytes = new byte[4];
            _fs.Read(lenBytes, 0, P_SIZE);

            int len = BitConverter.ToInt32(lenBytes, 0);

            byte[] data = new byte[len * 2];
            _fs.Read(data, 0, data.Length);

            return Encoding.Unicode.GetString(data);
        }

        public void Close()
        {
            _fs?.Flush();
            _fs?.Close();
        }
    }
}