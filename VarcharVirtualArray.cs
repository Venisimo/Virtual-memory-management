using System;
using System.IO;
using Laba2TMP;

namespace TMPLab2
{
    public class VarcharVirtualArray : IVirtualArray
    {
        private const int PAGE_SIZE_BYTES = 512;
        private const int P_SIZE = 4;
        private const int ELEMENTS_PER_PAGE = PAGE_SIZE_BYTES / P_SIZE;
        private const int BITMAP_SIZE_BYTES = 16;
        private const int HEADER_OFFSET = 15;

        private string _fileName;
        private long _size;
        private int _pages;
        private int _maxStringLen;

        public int MaxStringLen 
        {
            get => _maxStringLen;
            set 
            {
                if (value <= 0) 
                {
                    throw new ArgumentOutOfRangeException("Значение длины строки не может быть меньше или равным 0!");
                }

                _maxStringLen = value;
            }
        }

        private Page[] _buffer;
        private FileStream _fs;
        private StringStorage _storage;

        public VarcharVirtualArray(string fileName, long size, int maxStringLen)
        {
            _fileName = fileName;
            _size = size;

            _pages = (int)((size + ELEMENTS_PER_PAGE - 1) / ELEMENTS_PER_PAGE);


            _buffer = new Page[3];
            for (int i = 0; i < 3; i++)
            {
                _buffer[i] = new Page("C");
                _buffer[i].AbsoluteNumber = -1;
            }

            MaxStringLen = maxStringLen;

            string storageName = Path.GetFileNameWithoutExtension(fileName) + ".dat";

            _storage = new StringStorage(storageName, MaxStringLen);

            bool exists = File.Exists(fileName);
            _fs = new FileStream(fileName, FileMode.OpenOrCreate, FileAccess.ReadWrite);

            if (!exists) InitializeFile();
            else ReadHeader();
        }

        private void InitializeFile()
        {
            _fs.WriteByte((byte)'V');
            _fs.WriteByte((byte)'M');

            _fs.Write(BitConverter.GetBytes(_size), 0, 8);
            _fs.WriteByte((byte)'V');
            _fs.Write(BitConverter.GetBytes(MaxStringLen), 0, 4);

            for (int i = 0; i < _pages; i++)
            { 
                WritePage(i, null);
            }
                
            _fs.Flush();
        }

        private void ReadHeader()
        {
            _fs.Seek(0, SeekOrigin.Begin);

            if (_fs.ReadByte() != 'V' || _fs.ReadByte() != 'M')
            { 
                throw new Exception("Неверный формат");
            }

            byte[] buf = new byte[8];

            _fs.Read(buf, 0, 8);
            _size = BitConverter.ToInt64(buf, 0);

            if (_fs.ReadByte() != 'V')
            { 
                throw new Exception("Неверный тип");
            }

            byte[] len = new byte[8];

            _fs.Read(len, 0, 4);
            MaxStringLen = BitConverter.ToInt32(len, 0);
        }

        private void WritePage(int pageNumber, Page page)
        {
            long offset = HEADER_OFFSET + (pageNumber * PAGE_SIZE_BYTES) + (BITMAP_SIZE_BYTES * pageNumber);
            _fs.Seek(offset, SeekOrigin.Begin);

            if (page == null)
            {
                _fs.Write(new byte[PAGE_SIZE_BYTES], 0, PAGE_SIZE_BYTES);
            }
            else
            {
                _fs.Write(page.Bitmap, 0, BITMAP_SIZE_BYTES);
                _fs.Write(page.Data, 0, PAGE_SIZE_BYTES);
            }
        }

        private Page ReadPage(int pageNumber)
        {
            long offset = HEADER_OFFSET + (pageNumber * PAGE_SIZE_BYTES) + (BITMAP_SIZE_BYTES * pageNumber);
            _fs.Seek(offset, SeekOrigin.Begin);

            Page p = new Page("C");
            p.AbsoluteNumber = pageNumber;

            _fs.Read(p.Bitmap, 0, BITMAP_SIZE_BYTES);
            _fs.Read(p.Data, 0, PAGE_SIZE_BYTES);

            return p;
        }

        private Page Load(int pageNumber)
        {
            for (int i = 0; i < 3; i++)
            {
                if (_buffer[i].AbsoluteNumber == pageNumber)
                { 
                    return _buffer[i];
                }
            }
                
            int evict = 0;
            for (int i = 1; i < 3; i++)
            {
                if (_buffer[i].LoadTime < _buffer[evict].LoadTime)
                { 
                    evict = i;
                }
            }

            if (_buffer[evict].Modified && (_buffer[evict].AbsoluteNumber != -1))
            { 
                WritePage(_buffer[evict].AbsoluteNumber, _buffer[evict]);
            }

            var page = ReadPage(pageNumber);
            page.LoadTime = DateTime.Now;

            _buffer[evict] = page;

            return page;
        }

        private Page GetPage(long index, out int offset)
        {
            if (index < 0 || index >= _size)
            { 
                throw new IndexOutOfRangeException();
            }

            int pageNumber = (int)(index / ELEMENTS_PER_PAGE);
            offset = (int)(index % ELEMENTS_PER_PAGE);

            return Load(pageNumber);
        }

        public void Write(long index, string value)
        {
            Page page = GetPage(index, out int offset);

            int addr = _storage.Write(value);

            int byteOffset = offset * P_SIZE;

            byte[] bytes = BitConverter.GetBytes(addr);
            Buffer.BlockCopy(bytes, 0, page.Data, byteOffset, P_SIZE);

            page.Modified = true;

            int byteIndex = offset / 8;
            int bitIndex = offset % 8;
            page.Bitmap[byteIndex] |= (byte)(1 << bitIndex);
        }

        public string Read(long index)
        {
            Page page = GetPage(index, out int offset);

            int byteOffset = offset * P_SIZE;

            int addr = BitConverter.ToInt32(page.Data, byteOffset);

            int byteIndex = offset / 8;
            int bitIndex = offset % 8;

            if ((page.Bitmap[byteIndex] & (1 << bitIndex)) == 0) return "Строка отсутствует";

            return _storage.Read(addr);
        }

        public string this[long i]
        {
            get => Read(i);
            set => Write(i, value);
        }

        public void Close()
        {
            foreach (var p in _buffer)
            {
                if (p.Modified && (p.AbsoluteNumber != -1))
                {
                    WritePage(p.AbsoluteNumber, p); 
                }
            }

            _fs?.Close();
            _storage?.Close();
        }
        public void PrintInfo()
        {
            Console.WriteLine($"Файл: {_fileName}");
            Console.WriteLine($"Размер массива: {_size} элементов");
            Console.WriteLine($"Страниц всего: {_pages}");
            Console.WriteLine($"Элементов на странице: {ELEMENTS_PER_PAGE}");
            Console.WriteLine("Состояние буфера:");
            for (int i = 0; i < _buffer.Length; i++)
            {
                Console.WriteLine($"  Слот {i}: страница {_buffer[i].AbsoluteNumber}, " +
                                  $"Модифицирована={_buffer[i].Modified}, " +
                                  $"время={_buffer[i].LoadTime:HH:mm:ss}");
            }
        }
    }
}