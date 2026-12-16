using System.Text;
using FileHomework.Shared;

namespace TextAnalyzer;

/// <summary>
/// Запис результату аналізу у файл <c>&lt;ім'я_файлу&gt;_stats.txt</c>.
///
/// Файл звіту створюється ПОРУЧ із проаналізованим файлом: якщо аналізували
/// <c>demo/sample-text/getting-things-in-order.txt</c>, звіт ляже в
/// <c>demo/sample-text/getting-things-in-order_stats.txt</c>.
///
/// Запис виконується через <see cref="StreamWriter"/> — потоково, рядок за рядком.
/// Це дзеркальне відображення читання через StreamReader: обидва класи працюють
/// з буфером у пам'яті й не «тягнуть» увесь файл у пам'ять одразу.
/// </summary>
public static class StatsReportWriter
{
    /// <summary>
    /// Створює файл звіту та повертає його повний шлях.
    /// </summary>
    /// <param name="stats">Обчислена статистика.</param>
    /// <param name="log">Куди написати повідомлення про створення звіту.</param>
    public static string Write(TextStatistics stats, TextWriter log)
    {
        string reportPath = BuildReportPath(stats.FilePath);

        // FileMode.Create через StreamWriter(шлях, false) — файл створюється заново.
        // Наслідок: повторний запуск аналізу оновлює звіт, а не додає дублікати.
        using (StreamWriter writer = new(reportPath, append: false, Encoding.UTF8))
        {
            WriteContent(writer, stats);
        }

        log.WriteLine($"\nЗвіт збережено у файл: {reportPath}");
        return reportPath;
    }

    /// <summary>
    /// Формує шлях звіту за схемою з завдання: &lt;ім'я_файлу&gt;_stats.txt.
    /// </summary>
    /// <remarks>
    /// Розширення вихідного файлу відкидається: "text.txt" → "text_stats.txt".
    /// Так файл звіту завжди має однаковий, передбачуваний вигляд.
    /// </remarks>
    public static string BuildReportPath(string sourceFilePath)
    {
        string fullPath = Path.GetFullPath(sourceFilePath);

        // Папка файлу (може бути null, якщо шлях виглядав просто як "text.txt").
        string? folder = Path.GetDirectoryName(fullPath);

        // Ім'я без розширення: "getting-things-in-order.txt" → "getting-things-in-order".
        string nameWithoutExtension = Path.GetFileNameWithoutExtension(fullPath);

        string reportFileName = $"{nameWithoutExtension}_stats.txt";

        return folder is null
            ? reportFileName
            : Path.Combine(folder, reportFileName);
    }

    /// <summary>Пише весь вміст звіту.</summary>
    private static void WriteContent(TextWriter writer, TextStatistics stats)
    {
        const string equalLine = "══════════════════════════════════════════════════════════════════";

        writer.WriteLine(equalLine);
        writer.WriteLine("  АНАЛІЗ ТЕКСТОВОГО ФАЙЛУ");
        writer.WriteLine(equalLine);
        writer.WriteLine($"Дата аналізу        : {stats.AnalyzedAt:yyyy-MM-dd HH:mm:ss}");
        writer.WriteLine($"Файл                : {stats.FilePath}");
        writer.WriteLine($"Ім'я файлу          : {Path.GetFileName(stats.FilePath)}");
        writer.WriteLine($"Розмір              : {stats.SizeBytes} байт ({SizeFormatter.Format(stats.SizeBytes)})");
        writer.WriteLine($"Кодування           : {stats.EncodingName}");
        writer.WriteLine($"Час аналізу         : {stats.Elapsed.TotalMilliseconds:F1} мс");
        writer.WriteLine();

        // ── Структура тексту ──────────────────────────────────────────────────────
        writer.WriteLine("─── СТРУКТУРА ТЕКСТУ " + new string('─', 53));
        writer.WriteLine($"  Рядків усього          : {stats.TotalLines}");
        writer.WriteLine($"  Рядків непорожніх      : {stats.NonEmptyLines}");
        writer.WriteLine($"  Абзаців                : {stats.Paragraphs}");
        writer.WriteLine($"  Речень                 : {stats.SentencesCount}");
        writer.WriteLine();

        // ── Слова ─────────────────────────────────────────────────────────────────
        writer.WriteLine("─── СЛОВА ТА СИМВОЛИ " + new string('─', 53));
        writer.WriteLine($"  Слів усього            : {stats.WordsCount}");
        writer.WriteLine($"  Унікальних слів        : {stats.UniqueWordsCount}");
        writer.WriteLine($"  Середня довжина слова  : {stats.AverageWordLength:F2} симв.");
        writer.WriteLine($"  Слів у реченні (сер.)  : {stats.AverageWordsPerSentence:F2}");
        writer.WriteLine($"  Найдовше слово         : «{stats.LongestWord}» ({stats.LongestWord.Length} симв.)");
        writer.WriteLine();
        writer.WriteLine($"  Символів з пробілами   : {stats.CharactersWithSpaces}");
        writer.WriteLine($"  Символів без пробілів  : {stats.CharactersWithoutSpaces}");
        writer.WriteLine($"  Літер                  : {stats.LettersCount}");
        writer.WriteLine($"  Цифр                   : {stats.DigitsCount}");
        writer.WriteLine();
        writer.WriteLine($"  Час читання (оцінка)   : {FormatReadingTime(stats.ReadingTime)}  (200 слів/хв)");
        writer.WriteLine();

        // ── Топ-10 слів ───────────────────────────────────────────────────────────
        writer.WriteLine("─── 10 НАЙЧАСТІШИХ СЛІВ " + new string('─', 50));
        WriteTopTable(writer, stats.TopWords);
        writer.WriteLine();

        // ── Бонус: без службових слів ─────────────────────────────────────────────
        writer.WriteLine("─── БОНУС: 10 НАЙЧАСТІШИХ ЗМІСТОВНИХ СЛІВ " + new string('─', 33));
        writer.WriteLine("  (без прийменників, сполучників і займенників)");
        WriteTopTable(writer, stats.TopMeaningfulWords);
        writer.WriteLine();

        // ── Пояснення до методики ─────────────────────────────────────────────────
        writer.WriteLine("─── ЯК РАХУВАЛОСЯ " + new string('─', 56));
        writer.WriteLine("  • Файл читався через StreamReader рядок за рядком; кодування визначено за BOM.");
        writer.WriteLine("  • Словом вважається послідовність літер/цифр, де можливі апострофи та дефіси:");
        writer.WriteLine("    «п'ять», «будь-який», «2026» — це по одному слову.");
        writer.WriteLine("  • Реченням вважається фрагмент, що закінчується . ! ? або … і містить хоч одне слово.");
        writer.WriteLine("  • Абзац — блок тексту, відокремлений порожнім рядком.");
        writer.WriteLine("  • Регістр не враховується: «Файл» і «файл» — одне слово.");
        writer.WriteLine("  • РІЗНІ ФОРМИ одного слова вважаються різними словами («файл» і «файлів» окремо).");
        writer.WriteLine("    Це особливість простої методики: щоб об'єднувати форми, потрібна лематизація.");
        writer.WriteLine();
        writer.WriteLine(equalLine);
        writer.WriteLine($"  Звіт створено програмою TextAnalyzer · {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        writer.WriteLine(equalLine);
    }

    /// <summary>Виводить таблицю найчастіших слів із «стовпчиковою» діаграмою.</summary>
    private static void WriteTopTable(TextWriter writer, List<WordFrequency> words)
    {
        if (words.Count == 0)
        {
            writer.WriteLine("  (у тексті немає слів)");
            return;
        }

        // Ширина колонки зі словом — за найдовшим словом у списку, але не менше 10 символів.
        int wordWidth = 10;

        foreach (WordFrequency item in words)
        {
            wordWidth = Math.Max(wordWidth, item.Word.Length);
        }

        int index = 1;

        foreach (WordFrequency item in words)
        {
            // Діаграма: 1 квадратик за кожне входження, максимум 30 — щоб не ламати верстку.
            string bar = new string('█', Math.Min(item.Count, 30));

            writer.WriteLine(
                $"  {index,2}. {item.Word.PadRight(wordWidth)} {WordForms.Times(item.Count),10}  {item.Percent,6:F2}%  {bar}");

            index++;
        }
    }

    /// <summary>Форматує час читання у вигляді «1 хв 24 с».</summary>
    private static string FormatReadingTime(TimeSpan time)
    {
        if (time.TotalSeconds < 1)
        {
            return "менше секунди";
        }

        int minutes = (int)time.TotalMinutes;
        int seconds = time.Seconds;

        return minutes > 0 ? $"{minutes} хв {seconds} с" : $"{seconds} с";
    }
}
