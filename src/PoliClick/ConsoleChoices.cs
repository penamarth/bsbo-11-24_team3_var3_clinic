using System.Globalization;
using System.Text;

namespace PoliClick;

internal static class ConsoleChoices
{
    private const string Escape = "\u001b[";
    private const int MaxVisibleRows = 8;

    public static bool IsTerminal => !Console.IsInputRedirected && !Console.IsOutputRedirected;

    public static string Read<T>(IReadOnlyList<T> items, Func<T, string> describe, string prompt,
        string? backLabel = null, bool selectBack = false)
    {
        var rows = items.Select((item, index) => $"{index + 1}. {describe(item)}").ToList();
        var backIndex = backLabel is null ? -1 : rows.Count;
        if (backLabel is not null)
            rows.Add($"0. {backLabel}");

        var visibleRows = GetVisibleRows(rows.Count);
        if (visibleRows > 0)
            return ReadWithArrows(rows, prompt, backIndex, selectBack, visibleRows);

        foreach (var row in rows)
            Console.WriteLine($"  {row}");
        return ReadLine(prompt);
    }

    public static string ReadLine(string prompt)
    {
        if (IsTerminal)
            Console.Write($"{prompt} > ");
        else
            Console.WriteLine(prompt);

        return Console.ReadLine() ?? throw new EndOfStreamException();
    }

    private static int GetVisibleRows(int count)
    {
        var terminal = Environment.GetEnvironmentVariable("TERM");
        if (!IsTerminal || string.IsNullOrEmpty(terminal) || terminal == "dumb")
            return 0;

        try
        {
            return Math.Min(count, Math.Clamp(Console.WindowHeight - 3, 0, MaxVisibleRows));
        }
        catch (IOException)
        {
            return 0;
        }
    }

    private static string ReadWithArrows(IReadOnlyList<string> rows, string prompt, int backIndex,
        bool selectBack, int visibleRows)
    {
        var selected = selectBack && backIndex >= 0 ? backIndex : 0;
        var firstRow = Math.Max(0, selected - visibleRows + 1);
        var input = new StringBuilder();

        Draw();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.KeyChar is '\u0004' or '\u001a')
                throw new EndOfStreamException();

            switch (key.Key)
            {
                case ConsoleKey.Enter:
                    Console.WriteLine();
                    if (input.Length > 0)
                        return input.ToString().Trim();
                    return selected == backIndex ? "0" : (selected + 1).ToString(CultureInfo.InvariantCulture);

                case ConsoleKey.Escape when backIndex >= 0:
                    Console.WriteLine();
                    return "0";

                case ConsoleKey.UpArrow:
                case ConsoleKey.DownArrow:
                    var direction = key.Key == ConsoleKey.UpArrow ? -1 : 1;
                    selected = (selected + direction + rows.Count) % rows.Count;
                    firstRow = Math.Clamp(firstRow, Math.Max(0, selected - visibleRows + 1),
                        Math.Min(selected, rows.Count - visibleRows));
                    input.Clear();
                    break;

                case ConsoleKey.Backspace when input.Length > 0:
                    input.Length--;
                    break;

                default:
                    if (char.IsControl(key.KeyChar))
                        continue;
                    input.Append(key.KeyChar);
                    break;
            }

            Console.Write($"{Escape}{visibleRows + 1}F{Escape}J");
            Draw();
        }

        void Draw()
        {
            // Каждая строка занимает один ряд, чтобы перерисовка оставалась в пределах списка.
            Console.Write($"{Escape}?7l");
            try
            {
                for (var index = firstRow; index < firstRow + visibleRows; index++)
                    Console.WriteLine($"{(index == selected ? "> " : "  ")}{rows[index]}");

                var backHint = backIndex >= 0 ? ", Esc — пункт 0" : "";
                var position = rows.Count > visibleRows ? $" | {selected + 1} из {rows.Count}" : "";
                Console.WriteLine($"↑/↓ — выбор, Enter — применить{backHint}{position}");
                Console.Write($"{prompt} > {input}");
            }
            finally
            {
                Console.Write($"{Escape}?7h");
            }
        }
    }
}
