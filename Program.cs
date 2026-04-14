using System;

namespace TMPLab2
{
    class Program
    {
        /// <summary>
        /// Главная точка входа для приложения.
        /// </summary>
        static void Main()
        {
            var processor = new CommandProcessor();
            processor.Run();
        }
    }
}