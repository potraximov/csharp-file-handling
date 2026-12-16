using System.Text;
using FileHomework.Shared;
using TextAnalyzer;

// ═══════════════════════════════════════════════════════════════════════════════
//  ЗАВДАННЯ 2. «АНАЛІЗАТОР ТЕКСТУ»
//
//  Що робить програма:
//    1. Читає текстовий файл ЧЕРЕЗ StreamReader (рядок за рядком, з визначенням кодування).
//    2. Рахує статистику: рядки, абзаци, слова, речення, символи, літери, цифри.
//    3. Будує список 10 найчастіших слів (+ бонус: топ-10 без службових слів).
//    4. Зберігає звіт у файл <ім'я_файлу>_stats.txt (поруч із проаналізованим файлом).
//
//  Як запускати:
//    • dotnet run                       → аналізує демонстраційний текст, який створює сам;
//    • dotnet run -- шлях/до/файлу.txt  → аналізує ваш файл;
//    • dotnet run -- --help             → довідка.
//
//  Гарного настрою! 📖
// ═══════════════════════════════════════════════════════════════════════════════

try
{
    Console.OutputEncoding = System.Text.Encoding.UTF8;
}
catch (IOException)
{
    // Не критично: кодування консолі змінити вдається не завжди.
}

// ── Розбір аргументів ─────────────────────────────────────────────────────────
// --help / -h / /? — довідка. Усе інше, що не починається з «-», вважаємо шляхом до файлу.
bool showHelp = args.Any(argument =>
    argument.Equals("--help", StringComparison.OrdinalIgnoreCase) ||
    argument.Equals("-h", StringComparison.OrdinalIgnoreCase) ||
    argument == "/?");

string? fileArgument = args.FirstOrDefault(argument => !argument.StartsWith('-'));

PrintBanner();

if (showHelp)
{
    PrintHelp();
    return;
}

// ── Який файл аналізуємо ──────────────────────────────────────────────────────
string filePath;
bool demoMode = fileArgument is null;

if (demoMode)
{
    // Демо-режим: створюємо файл-зразок у demo/sample-text/.
    string demoRoot = Path.Combine(Environment.CurrentDirectory, "demo");

    filePath = SampleTextBuilder.Build(demoRoot);

    Console.WriteLine("Демо-режим: аналізуємо текст-зразок, який щойно створила програма.");
    Console.WriteLine("(щоб проаналізувати власний файл: dotnet run -- шлях/до/файлу.txt)\n");
}
else
{
    filePath = fileArgument!;
}

// ── Читання файлу через StreamReader ──────────────────────────────────────────
// Зверніть увагу: усі потенційні проблеми обробляються окремо, щоб користувач
// отримав зрозуміле повідомлення, а не «стек викликів» на пів екрана.
TextFileContent content;

try
{
    content = TextFileReader.Read(filePath);
}
catch (FileNotFoundException ex)
{
    Console.WriteLine($"Файл не знайдено: {ex.FileName}");
    Console.WriteLine("Перевірте шлях або запустіть без аргументів, щоб проаналізувати демо-текст.");
    return;
}
catch (DirectoryNotFoundException)
{
    Console.WriteLine($"Папки з файлом не існує: {Path.GetDirectoryName(Path.GetFullPath(filePath))}");
    return;
}
catch (UnauthorizedAccessException ex)
{
    Console.WriteLine($"Немає прав на читання файлу: {ex.Message}");
    return;
}
catch (ArgumentException ex)
{
    Console.WriteLine($"Некоректний шлях: {ex.Message}");
    return;
}
catch (IOException ex)
{
    // Наприклад, файл зайнятий іншою програмою або це взагалі не файл, а пристрій.
    Console.WriteLine($"Помилка читання файлу: {ex.Message}");
    return;
}

// ── Обчислення статистики ─────────────────────────────────────────────────────
TextStatistics stats = TextStatisticsCalculator.Calculate(content);

// ── Вивід у консоль ───────────────────────────────────────────────────────────
PrintStats(stats, content);

// ── Запис звіту у файл ────────────────────────────────────────────────────────
string reportPath = StatsReportWriter.Write(stats, Console.Out);

if (demoMode)
{
    Console.WriteLine("\nЩо подивитися далі:");
    Console.WriteLine($"  • текст-зразок → {content.FullPath}");
    Console.WriteLine($"  • звіт         → {reportPath}");
    Console.WriteLine("  • свій файл    → dotnet run -- /шлях/до/файлу.txt");
}

Console.WriteLine("\nГотово! Тепер ви знаєте про текст навіть більше, ніж він сам про себе 🙂");

// ─────────────────────────────────────────────────────────────────────────────
// Локальні функції
// ─────────────────────────────────────────────────────────────────────────────

static void PrintBanner()
{
    Console.WriteLine("╔══════════════════════════════════════════════════════════════════════╗");
    Console.WriteLine("║   ЗАВДАННЯ 2. АНАЛІЗАТОР ТЕКСТУ (StreamReader + статистика)          ║");
    Console.WriteLine("║   рядки · слова · речення · топ-10 слів · звіт у файл · .NET 8       ║");
    Console.WriteLine("╚══════════════════════════════════════════════════════════════════════╝");
    Console.WriteLine();
}

static void PrintHelp()
{
    Console.WriteLine("Використання:");
    Console.WriteLine("  TextAnalyzer [шлях-до-файлу]");
    Console.WriteLine();
    Console.WriteLine("Аргументи:");
    Console.WriteLine("  шлях-до-файлу   Текстовий файл для аналізу.");
    Console.WriteLine("                  Не вказано — програма створить і проаналізує демо-текст.");
    Console.WriteLine();
    Console.WriteLine("Ключі:");
    Console.WriteLine("  -h, --help      Ця довідка.");
    Console.WriteLine();
    Console.WriteLine("Приклади:");
    Console.WriteLine("  dotnet run --project TextAnalyzer");
    Console.WriteLine("  dotnet run --project TextAnalyzer -- ~/Documents/notes.txt");
}

static void PrintStats(TextStatistics stats, TextFileContent content)
{
    Console.WriteLine("─── ФАЙЛ ───────────────────────────────────────────────────────────────────");
    Console.WriteLine($"  Шлях            : {content.FullPath}");
    Console.WriteLine($"  Розмір          : {stats.SizeBytes} байт ({SizeFormatter.Format(stats.SizeBytes)})");
    Console.WriteLine($"  Кодування       : {stats.EncodingName}");
    Console.WriteLine($"  Час аналізу     : {stats.Elapsed.TotalMilliseconds:F1} мс");

    // Показуємо перші рядки файлу — щоб було видно, ЩО саме ми аналізували.
    Console.WriteLine("\n  Перші рядки файлу:");

    foreach (string line in content.Lines.Take(3))
    {
        // Обрізаємо задовгі рядки, щоб консоль не «розповзалася».
        string preview = line.Length > 68 ? line[..65] + "..." : line;
        Console.WriteLine($"    | {preview}");
    }

    Console.WriteLine("\n─── СТРУКТУРА ТЕКСТУ ───────────────────────────────────────────────────────");
    Console.WriteLine($"  Рядків усього          : {stats.TotalLines}   (непорожніх: {stats.NonEmptyLines})");
    Console.WriteLine($"  Абзаців                : {stats.Paragraphs}");
    Console.WriteLine($"  Речень                 : {stats.SentencesCount}");

    Console.WriteLine("\n─── СЛОВА ТА СИМВОЛИ ───────────────────────────────────────────────────────");
    Console.WriteLine($"  Слів усього            : {stats.WordsCount}   (унікальних: {stats.UniqueWordsCount})");
    Console.WriteLine($"  Середня довжина слова  : {stats.AverageWordLength:F2} симв.");
    Console.WriteLine($"  Слів у реченні (сер.)  : {stats.AverageWordsPerSentence:F2}");
    Console.WriteLine($"  Найдовше слово         : «{stats.LongestWord}»");
    Console.WriteLine($"  Символів з пробілами   : {stats.CharactersWithSpaces}   (без пробілів: {stats.CharactersWithoutSpaces})");
    Console.WriteLine($"  Літер / цифр           : {stats.LettersCount} / {stats.DigitsCount}");
    Console.WriteLine($"  Час читання (оцінка)   : {FormatReadingTime(stats.ReadingTime)}");

    Console.WriteLine("\n─── 10 НАЙЧАСТІШИХ СЛІВ ─────────────────────────────────────────────────────");
    PrintTopTable(stats.TopWords);

    Console.WriteLine("\n─── БОНУС: 10 НАЙЧАСТІШИХ ЗМІСТОВНИХ СЛІВ ──────────────────────────────────");
    PrintTopTable(stats.TopMeaningfulWords);
}

static void PrintTopTable(List<WordFrequency> words)
{
    if (words.Count == 0)
    {
        Console.WriteLine("  (у тексті немає слів)");
        return;
    }

    int index = 1;

    foreach (WordFrequency item in words)
    {
        string bar = new string('█', Math.Min(item.Count, 25));

        // WordForms.Times дає правильну форму: «1 раз», «2 рази», «6 разів».
        Console.WriteLine($"  {index,2}. {item.Word,-16} {WordForms.Times(item.Count),10} {item.Percent,6:F2}%  {bar}");
        index++;
    }
}

static string FormatReadingTime(TimeSpan time)
{
    if (time.TotalSeconds < 1)
    {
        return "менше секунди";
    }

    int minutes = (int)time.TotalMinutes;
    int seconds = time.Seconds;

    return minutes > 0 ? $"{minutes} хв {seconds} с" : $"{seconds} с";
}
