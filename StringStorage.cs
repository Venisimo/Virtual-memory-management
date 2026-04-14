using System;
using System.IO;
using System.Text;

namespace TMPLab2
{
    public class StringStorage
    {
        private FileStream _fs;
        private long _writeOffset;

        public StringStorage(string fileName)
        {
            bool exists = File.Exists(fileName);

            _fs = new FileStream(fileName, FileMode.OpenOrCreate, FileAccess.ReadWrite);

            _writeOffset = exists ? _fs.Length : 0;
        }

        public int Write(string s)
        {
            byte[] data = Encoding.Unicode.GetBytes(s);
            int len = s.Length;

            long address = _writeOffset;

            _fs.Seek(_writeOffset, SeekOrigin.Begin);

            // [length][data]
            _fs.Write(BitConverter.GetBytes(len), 0, 4);
            _fs.Write(data, 0, data.Length);

            _writeOffset += 4 + data.Length;

            return (int)address;
        }

        public string Read(int address)
        {
            _fs.Seek(address, SeekOrigin.Begin);

            byte[] lenBytes = new byte[4];
            _fs.Read(lenBytes, 0, 4);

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