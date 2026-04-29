using System;
using System.IO;
using Laba2TMP;
using TMPLab2;

public class IntVirtualArray : IVirtualArray
{
    private const int PAGE_SIZE_BYTES = 512;
    private const int INT_SIZE = 4;
    private const int ELEMENTS_PER_PAGE = PAGE_SIZE_BYTES / INT_SIZE; // 128
    private const int BITMAP_SIZE_BYTES = 16;
    private const int DATA_SIZE_BYTES = 512;
    private const int HEADER_OFFSET = 11;

    private string _fileName;
    private long _arraySize;
    private int _pagesCount;
    private Page[] _buffer;
    private FileStream _fileStream;

    public IntVirtualArray(string fileName, long arraySize)
    {
        _fileName = fileName;
        _arraySize = arraySize;

        _pagesCount = (int)((arraySize + ELEMENTS_PER_PAGE - 1) / ELEMENTS_PER_PAGE);

        _buffer = new Page[3];
        for (int i = 0; i < 3; i++)
        {
            _buffer[i] = new Page("I");
            _buffer[i].AbsoluteNumber = -1;
        }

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
        _fileStream.WriteByte((byte)'I');

        for (int i = 0; i < _pagesCount; i++) WritePageToFile(i, null);

        _fileStream.Flush();
    }

    private void ReadHeader()
    {
        _fileStream.Seek(0, SeekOrigin.Begin);

        if ((_fileStream.ReadByte() != 'V') || (_fileStream.ReadByte() != 'M'))
        { 
            throw new Exception("Неверный формат");
        }

        byte[] buf = new byte[8];

        _fileStream.Read(buf, 0, 8);
        _arraySize = BitConverter.ToInt64(buf, 0);

        if (_fileStream.ReadByte() != 'I')
        { 
            throw new Exception("Неверный тип");
        }
            
    }

    private void WritePageToFile(int pageNumber, Page page)
    {
        long offset = HEADER_OFFSET + (pageNumber * PAGE_SIZE_BYTES) + (BITMAP_SIZE_BYTES * pageNumber);
        _fileStream.Seek(offset, SeekOrigin.Begin);

        if (page == null)
        {
            _fileStream.Write(new byte[PAGE_SIZE_BYTES], 0, PAGE_SIZE_BYTES);
        }
        else
        {
            _fileStream.Write(page.Bitmap, 0, BITMAP_SIZE_BYTES);
            _fileStream.Write(page.Data, 0, DATA_SIZE_BYTES);
        }
    }

    private Page ReadPageFromFile(int pageNumber)
    {
        long offset = HEADER_OFFSET + (pageNumber * PAGE_SIZE_BYTES) + (BITMAP_SIZE_BYTES * pageNumber);
        _fileStream.Seek(offset, SeekOrigin.Begin);

        Page page = new Page("I");
        page.AbsoluteNumber = pageNumber;

        _fileStream.Read(page.Bitmap, 0, BITMAP_SIZE_BYTES);
        _fileStream.Read(page.Data, 0, DATA_SIZE_BYTES);

        return page;
    }

    private int FindPage(int pageNumber)
    {
        for (int i = 0; i < _buffer.Length; i++)
        {
            if (_buffer[i].AbsoluteNumber == pageNumber)
            { 
                return i;
            } 
        }
        return -1;
    }

    private int SelectEvict()
    {
        int idx = 0;
        DateTime t = _buffer[0].LoadTime;

        for (int i = 1; i < _buffer.Length; i++)
        {
            if (_buffer[i].LoadTime < t)
            {
                t = _buffer[i].LoadTime;
                idx = i;
            }
        }
        return idx;
    }

    private Page LoadPage(int pageNumber)
    {
        int i = FindPage(pageNumber);
        if (i != -1)
        {
            _buffer[i].LoadTime = DateTime.Now;
            return _buffer[i];
        }

        int evict = SelectEvict();
        var old = _buffer[evict];

        if (old.Modified && (old.AbsoluteNumber != -1))
        { 
            WritePageToFile(old.AbsoluteNumber, old);
        }
            
        var page = ReadPageFromFile(pageNumber);
        page.LoadTime = DateTime.Now;

        _buffer[evict] = page;
        return page;
    }

    private Page GetPage(long index, out int offset)
    {
        if (index < 0 || index >= _arraySize)
        { 
            throw new IndexOutOfRangeException();
        }

        int pageNumber = (int)(index / ELEMENTS_PER_PAGE);
        offset = (int)(index % ELEMENTS_PER_PAGE);

        return LoadPage(pageNumber);
    }

    public int Read(long index)
    {
        Page page = GetPage(index, out int offset);

        int byteOffset = offset * INT_SIZE;
        return BitConverter.ToInt32(page.Data, byteOffset);
    }

    public void Write(long index, int value)
    {
        Page page = GetPage(index, out int offset);

        int byteOffset = offset * INT_SIZE;

        byte[] bytes = BitConverter.GetBytes(value);
        Buffer.BlockCopy(bytes, 0, page.Data, byteOffset, INT_SIZE);

        page.Modified = true;

        int byteIndex = offset / 8;
        int bitIndex = offset % 8;
        page.Bitmap[byteIndex] |= (byte)(1 << bitIndex);
    }

    public int this[long index]
    {
        get => Read(index);
        set => Write(index, value);
    }

    public void Close()
    {
        foreach (var p in _buffer)
        {
            if (p.Modified && (p.AbsoluteNumber != -1))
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