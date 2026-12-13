using System;
using System.Collections.Generic;

namespace SRMultiplayer
{
    internal sealed class ConsoleInput
    {
        private const int HistoryLimit = 10;
        private readonly List<string> history = new List<string>();
        private string line = "";
        private int index = -1;
        internal event Action<string> OnInputText;

        internal void Update()
        {
            if (!Console.KeyAvailable) return;
            var key = Console.ReadKey(true);
            switch (key.Key)
            {
                case ConsoleKey.Enter:
                    Console.WriteLine();
                    string command = line;
                    line = "";
                    index = -1;
                    if (!string.IsNullOrWhiteSpace(command))
                    {
                        history.Insert(0, command);
                        if (history.Count > HistoryLimit) history.RemoveAt(HistoryLimit);
                        OnInputText?.Invoke(command);
                    }
                    break;
                case ConsoleKey.Backspace:
                    if (line.Length > 0) line = line.Substring(0, line.Length - 1);
                    break;
                case ConsoleKey.Escape:
                    line = "";
                    index = -1;
                    break;
                case ConsoleKey.UpArrow:
                case ConsoleKey.DownArrow:
                    if (history.Count == 0)
                    {
                        Console.WriteLine(Loc.T("История команд пуста"));
                        break;
                    }
                    int step = key.Key == ConsoleKey.UpArrow ? 1 : -1;
                    index = Math.Max(-1, Math.Min(history.Count - 1, index + step));
                    line = index < 0 ? "" : history[index];
                    break;
                default:
                    if (!char.IsControl(key.KeyChar) && line.Length < Console.BufferWidth - 3)
                        line += key.KeyChar;
                    break;
            }
            RedrawInputLine();
        }

        internal void ClearLine()
        {
            int length = Console.CursorLeft;
            Console.CursorLeft = 0;
            Console.Write(new string(' ', length));
            Console.CursorLeft = 0;
        }

        internal void RedrawInputLine()
        {
            if (Console.CursorLeft != 0) ClearLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("> " + line);
        }
    }
}
