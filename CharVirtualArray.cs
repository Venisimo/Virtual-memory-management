using System;
using System.IO;
using System.Text;
using TMPLab2;

namespace Laba2TMP
{
    public class CharVirtualArray : IVirtualArray
    {
        private const int CHAR_SIZE = 2;
        private const int ELEMENTS_PER_PAGE = 128;
        private const int BITMAP_SIZE_BYTES = 16;
        private const int HEADER_OFFSET = 15;

        private string _fileName;
        private long _arraySize;
        private int _pagesCount;
        private Page[] _buffer;
        private FileStream _fileStream;
        private int _stringLen;
        private int _pageSize;

        public int StringLen
        {
            get => _stringLen;
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException("Значение длины строки не может быть меньше или равным 0!");
                }

                _stringLen = value;
            }
        }

        public int PageSize
        {
            get => _pageSize;
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException("Значение длины строки не может быть меньше или равным 0!");
                }

                _pageSize = value;
            }
        }


        public CharVirtualArray(string fileName, long arraySize, int StringLen)
        {
            _fileName = fileName;
            _arraySize = arraySize;

            _pagesCount = (int)((arraySize + ELEMENTS_PER_PAGE - 1) / ELEMENTS_PER_PAGE);

            _buffer = new Page[3];
            for (int i = 0; i < 3; i++)
            {
                _buffer[i] = new Page("C");
                _buffer[i].AbsoluteNumber = -1;
            }

            this.StringLen = StringLen;

            PageSize = ELEMENTS_PER_PAGE * CHAR_SIZE * this.StringLen;

            bool fileExists = File.Exists(fileName);
            _fileStream = new FileStream(fileName, FileMode.OpenOrCreate, FileAccess.ReadWrite);

            if (!fileExists) InitializeFile();
            else ReadHeader();
        }

        private void InitializeFile()
        {
            _fileStream.WriteByte((byte)'V');
            _fileStream.WriteByte((byte)'M');

            _fileStream.Write(BitConverter.GetBytes(_arraySize), 0, 8);
            _fileStream.WriteByte((byte)'C');

            _fileStream.Write(BitConverter.GetBytes(StringLen), 0, 4);

            for (int i = 0; i < _pagesCount; i++)
            { 
                WritePageToFile(i, null);
            }

            _fileStream.Flush();
        }

        private void ReadHeader()
        {
            _fileStream.Seek(0, SeekOrigin.Begin);

            if (_fileStream.ReadByte() != 'V' || _fileStream.ReadByte() != 'M')
            { 
                throw new Exception("Неверный формат");
            }

            byte[] buf = new byte[8];

            _fileStream.Read(buf, 0, 8);
            _arraySize = BitConverter.ToInt64(buf, 0);

            if (_fileStream.ReadByte() != 'C')
            { 
                throw new Exception("Неверный тип");
            }

            byte[] lenBuf = new byte[4];
            _fileStream.Read(lenBuf, 0, 4);
            StringLen = BitConverter.ToInt32(lenBuf, 0);

            PageSize = ELEMENTS_PER_PAGE * CHAR_SIZE * StringLen;
        }

        private void WritePageToFile(int pageNumber, Page page)
        {
            long offset = HEADER_OFFSET + (pageNumber * PageSize) + (BITMAP_SIZE_BYTES * pageNumber);
            _fileStream.Seek(offset, SeekOrigin.Begin);

            if (page == null)
            {
                _fileStream.Write(new byte[PageSize], 0, PageSize);
            }
            else
            {
                _fileStream.Write(page.Bitmap, 0, BITMAP_SIZE_BYTES);
                _fileStream.Write(page.Data, 0, PageSize);
            }
        }

        private Page ReadPageFromFile(int pageNumber)
        {
            long offset = HEADER_OFFSET + (pageNumber * PageSize) + (BITMAP_SIZE_BYTES * pageNumber);
            _fileStream.Seek(offset, SeekOrigin.Begin);

            Page page = new Page("C", PageSize);
            page.AbsoluteNumber = pageNumber;

            _fileStream.Read(page.Bitmap, 0, BITMAP_SIZE_BYTES);
            _fileStream.Read(page.Data, 0, PageSize);

            return page;
        }

        private Page GetPage(long index, out int offset)
        {
            if (index < 0 || index >= _arraySize * StringLen * CHAR_SIZE)
            {
                throw new IndexOutOfRangeException();
            }

            int pageNumber = (int)(index / PageSize);
            offset = (int)(index % PageSize);

            return LoadPage(pageNumber);
        }

        private Page LoadPage(int pageNumber)
        {
            for (int i = 0; i < _buffer.Length; i++)
            {
                if (_buffer[i].AbsoluteNumber == pageNumber)
                {
                    _buffer[i].LoadTime = DateTime.Now;
                    return _buffer[i];
                }
            }

            int evict = 0;
            for (int i = 1; i < _buffer.Length; i++)
            {
                if (_buffer[i].LoadTime < _buffer[evict].LoadTime)
                { 
                    evict = i;
                }
                    
            }

            var old = _buffer[evict];
            if (old.Modified && old.AbsoluteNumber != -1)
            {
                WritePageToFile(old.AbsoluteNumber, old);
            }

            var page = ReadPageFromFile(pageNumber);
            page.LoadTime = DateTime.Now;

            _buffer[evict] = page;
            return page;
        }

        public byte Read(long index)
        {
            Page page = GetPage(index, out int offset);
            return page.Data[offset];
        }

        public void Write(long index, byte value)
        {
            Page page = GetPage(index, out int offset);

            page.Data[offset] = value;
            page.Modified = true;

            int stringSize = StringLen * CHAR_SIZE;
            int stringIndex = offset / stringSize;

            int byteIndex = stringIndex / 8;
            int bitIndex = stringIndex % 8;
            page.Bitmap[byteIndex] |= (byte)(1 << bitIndex);
        }

        public byte this[long index]
        {
            get => Read(index);
            set => Write(index, value);
        }

        public void WriteString(long index, string value)
        {

            if (value.Length > StringLen)
            {
                value = value.Substring(0, StringLen);
            }
            else
            {
                value = value.PadRight(StringLen);
            }

            byte[] bytes = Encoding.Unicode.GetBytes(value);

            long byteOffset = index * StringLen * CHAR_SIZE;

            for (int i = 0; i < bytes.Length; i++)
            { 
                Write(byteOffset + i, bytes[i]);
            }
                
        }

        public string ReadString(long index)
        {
            long byteOffset = index * StringLen * CHAR_SIZE;
            byte[] bytes = new byte[StringLen * CHAR_SIZE];

            for (int i = 0; i < bytes.Length; i++)
            { 
                bytes[i] = Read(byteOffset + i);
            }

            return Encoding.Unicode.GetString(bytes).TrimEnd();
        }

        public long CharSize => _arraySize / CHAR_SIZE;

        public void Close()
        {
            foreach (var p in _buffer)
            {
                if (p.Modified && p.AbsoluteNumber != -1)
                { 
                    WritePageToFile(p.AbsoluteNumber, p);
                }
            }

            _fileStream?.Close();
        }
        public void PrintInfo()
        {
            Console.WriteLine($"Файл: {_fileName}");
            Console.WriteLine($"Размер массива: {_arraySize} элементов");
            Console.WriteLine($"Страниц всего: {_pagesCount}");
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