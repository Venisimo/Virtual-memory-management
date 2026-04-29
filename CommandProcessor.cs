using System;
using System.IO;
using Laba2TMP;
using TMPLab2;

namespace TMPLab2
{
    public class CommandProcessor
    {
        private object _currentArray;

        public void Run()
        {
            Console.WriteLine("Система виртуальной памяти");
            Console.WriteLine("Help - список команд\n");

            while (true)
            {
                Console.Write("VM> ");
                string input = Console.ReadLine()?.Trim();

                if (string.IsNullOrEmpty(input))
                { 
                    continue;
                }
                    
                try
                {
                    if (!ProcessCommand(input))
                    { 
                        break;
                    }
                }
                catch (IOException ex)
                {
                    if (ex.Message.Contains("being used by another process"))
                    {
                        Console.WriteLine("Файл занят другим процессом");
                    }
                    else if (ex.Message.Contains("before the beginning of the file"))
                    {
                        Console.WriteLine("Неверное смещение в файле");
                    }
                    else
                    {
                        Console.WriteLine("Другая ошибка ввода-вывода: " + ex.Message);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Ошибка: " + ex.Message);
                }
            }
        }

        // ───────────────────────── DISPATCHER ─────────────────────────

        private bool ProcessCommand(string input)
        {
            int sp = input.IndexOf(' ');
            string cmd = (sp < 0 ? input : input.Substring(0, sp)).ToLower();
            string args = sp < 0 ? "" : input.Substring(sp + 1).Trim();

            switch (cmd)
            {
                case "create": 
                    CmdCreate(args); 
                    break;
                case "open": 
                    CmdOpen(args); 
                    break;
                case "input": 
                    CmdInput(args); 
                    break;
                case "print": 
                    CmdPrint(args); 
                    break;
                case "info": 
                    CmdInfo(); 
                    break;
                case "help": 
                    CmdHelp(); 
                    break;
                case "exit": 
                    Close(); 
                    return false;
                default:
                    Console.WriteLine("Неизвестная команда. Введите Help для справки.");
                    break;
            }

            return true;
        }

        // ───────────────────────── CREATE ─────────────────────────

        private void CmdCreate(string args)
        {
            var p = args.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (p.Length < 3)
            {
                Console.WriteLine("Использование: Create <файл> <int|char|varchar> <размер>");
                return;
            }

            string file = p[0];
            string type = p[1].ToLower();
            long size = long.Parse(p[2]);
            int lenString = 0;

            switch (type)
            {
                case "int":
                    _currentArray = new IntVirtualArray(file, size);
                    break;
                case "char":
                    if (p.Length < 4)
                    {
                        Console.WriteLine($"Для типа {type} необходимо указать длину строки");
                        return;
                    }

                    lenString = int.Parse(p[3]);
                    _currentArray = new CharVirtualArray(file, size, lenString);

                    break;
                case "varchar":
                    if (p.Length < 4)
                    {
                        Console.WriteLine($"Для типа {type} необходимо указать максимальную длину строки");
                        return;
                    }

                    lenString = int.Parse(p[3]);
                    _currentArray = new VarcharVirtualArray(file, size, lenString);

                    break;
                default:
                    Console.WriteLine("Неизвестный тип. Допустимые: int | char | varchar");
                    return;
            }

            string info = lenString > 0 ? $"рамзер={size}, длина строки={lenString}" : $"размер={size}";
            Console.WriteLine($"Создан {type}-массив: {file}, {info}");
        }

        // ───────────────────────── OPEN ─────────────────────────

        private void CmdOpen(string file)
        {
            if (!File.Exists(file))
            { 
                throw new FileNotFoundException(string.Format("Файл не найден: {0}", file));
            }
                

            SwapFileHeader header;
            using (var fs = new FileStream(file, FileMode.Open, FileAccess.Read))
            { 
                header = SwapFileHeader.ReadFrom(fs);
            }
                
            Close();

            switch (header.ArrayType)
            {
                case 'I':
                    _currentArray = new IntVirtualArray(file, header.ArraySize);
                    break;

                case 'C':
                    _currentArray = new CharVirtualArray(file, header.ArraySize, header.StringLen);
                    break;

                case 'V':
                    _currentArray = new VarcharVirtualArray(file, header.ArraySize, header.StringLen);
                    break;

                default:
                    throw new Exception(string.Format("Неизвестный тип массива в файле: '{0}'", header.ArrayType));
            }

            Console.WriteLine(string.Format("Открыт файл {0} (тип={1}, size={2})", file, header.ArrayType, header.ArraySize));
        }

        // ───────────────────────── INPUT ─────────────────────────

        private void CmdInput(string args)
        {
            Ensure();

            int index;
            string value;
            ParseIndexValue(args, out index, out value);

            if (_currentArray is IntVirtualArray)
            {
                var intVitrtualArray = (IntVirtualArray)_currentArray;
                int indexValue;
                if (!int.TryParse(value, out indexValue))
                { 
                    throw new Exception(string.Format($"Не удаётся преобразовать {value} в int"));
                }
                intVitrtualArray[index] = indexValue;
            }
            else if (_currentArray is CharVirtualArray)
            {
                var cva = (CharVirtualArray)_currentArray;
                if (value.Length != cva.StringLen)
                { 
                    throw new Exception($"Для char-массива значение должно быть ровно {cva.StringLen} символов");
                }
                    
                cva.WriteString(index, value);
            }
            else if (_currentArray is VarcharVirtualArray)
            {
                var vva = (VarcharVirtualArray)_currentArray;
                vva[index] = value;
            }
            else
            {
                throw new Exception("Неподдерживаемый тип массива");
            }

            Console.WriteLine(string.Format("[{0}] = {1}", index, value));
        }

        // ───────────────────────── PRINT ─────────────────────────

        private void CmdPrint(string args)
        {
            Ensure();

            int index = ParseIndex(args);
            string result;

            if (_currentArray is IntVirtualArray)
            {
                result = ((IntVirtualArray)_currentArray)[index].ToString();
            }
            else if (_currentArray is CharVirtualArray)
            {
                result = ((CharVirtualArray)_currentArray).ReadString(index).ToString();
            }
            else if (_currentArray is VarcharVirtualArray)
            {
                result = ((VarcharVirtualArray)_currentArray)[index];
            }
            else
            {
                throw new Exception("Неподдерживаемый тип массива");
            }

            Console.WriteLine(string.Format("[{0}] = {1}", index, result));
        }

        // ───────────────────────── INFO ─────────────────────────

        private void CmdInfo()
        {
            Ensure();
            ((IVirtualArray)_currentArray).PrintInfo();
        }

        // ───────────────────────── HELP ─────────────────────────

        private void CmdHelp()
        {
            Console.WriteLine(
                "Команды:\r\n" +
                "  Create <файл> <int|char|varchar> <размер>\r\n" +
                "      Создать виртуальный массив.\r\n" +
                "      Примеры:\r\n" +
                "        Create myarray.vm int 50000\r\n" +
                "        Create myarray.vm char 50000 20\r\n" +
                "        Create myarray.vm varchar 50000 20\r\n\r\n" +
                "  Open <файл>\r\n" +
                "      Открыть существующий файл виртуального массива.\r\n\r\n" +
                "  Input (<индекс>, <значение>)\r\n" +
                "      Записать значение в элемент массива.\r\n" +
                "      Примеры:\r\n" +
                "        Input (5, 42)\r\n" +
                "        Input (5, hello world)\r\n\r\n" +
                "  Print (<индекс>)\r\n" +
                "      Вывести значение элемента массива.\r\n\r\n" +
                "  Info\r\n" +
                "      Показать информацию о текущем массиве и буфере.\r\n\r\n" +
                "  Help\r\n" +
                "      Показать эту справку.\r\n\r\n" +
                "  Exit\r\n" +
                "      Завершить программу.\r\n"
            );
        }

        // ───────────────────────── CLOSE ─────────────────────────

        private void Close()
        {
            if (_currentArray is IVirtualArray)
            {
                ((IVirtualArray)_currentArray).Close();
                _currentArray = null;
            }
        }

        // Проверка на то что, открыт ли массив
        private void Ensure()
        {
            if (_currentArray == null)
            { 
                throw new Exception("Нет открытого массива. Используйте Create или Open.");
            }
        }

        // Парсит:  (index, value)  или  (index, "value with spaces")
        private void ParseIndexValue(string s, out int index, out string value)
        {
            s = s.Trim().Trim('(', ')');

            int comma = s.IndexOf(',');
            if (comma < 0)
            { 
                throw new Exception("Ожидается формат: Input (<индекс>, <значение>)");
            }
                
            index = int.Parse(s.Substring(0, comma).Trim());
            value = s.Substring(comma + 1).Trim().Trim('"');
        }

        private int ParseIndex(string s)
        {
            s = s.Trim().Trim('(', ')').Trim();
            int idx;

            if (!int.TryParse(s, out idx))
            { 
                throw new Exception(string.Format("Неверный индекс: '{0}'", s));
            }
                
            return idx;
        }
    }
}
