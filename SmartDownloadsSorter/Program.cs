using FileHomework.Shared;
using SmartDownloadsSorter;

// ═══════════════════════════════════════════════════════════════════════════════
//  ЗАВДАННЯ 1. «РОЗУМНИЙ СОРТУВАЛЬНИК ПАПКИ ЗАВАНТАЖЕННЯ»
//
//  Що робить програма:
//    1. Дивиться, які файли лежать у вказаній папці (за замовчуванням — у власній
//       демонстраційній папці demo/Downloads, щоб не чіпати ваші реальні файли).
//    2. Розкладає їх по підпапках за розширенням: Images, Documents, Music, Videos,
//       Archives, Installers, Code, Other.
//    3. Якщо у підпапці вже є файл із таким ім'ям — до назви додається номер: photo (1).jpg.
//    4. Зберігає докладний звіт у файл: _reports/sorting-report-*.txt.
//
//  Як запускати:
//    • dotnet run                        → демо-папка (безпечно, файли створює сама програма);
//    • dotnet run -- --dry-run           → демо + пробний запуск (нічого не переміщається);
//    • dotnet run -- /шлях/до/папки      → сортувати реальну папку (спитає підтвердження);
//    • dotnet run -- /шлях --yes         → сортувати без підтвердження;
//    • dotnet run -- /шлях --dry-run     → показати план для реальної папки;
//    • dotnet run -- --help              → довідка.
//
//  Гарного настрою! 🙂
// ═══════════════════════════════════════════════════════════════════════════════

try
{
    Console.OutputEncoding = System.Text.Encoding.UTF8; // щоб кирилиця друкувалася коректно
}
catch (IOException)
{
    // Не критично: у деяких середовищах кодування консолі змінити неможливо.
}

// ── Розбір аргументів командного рядка ────────────────────────────────────────
bool dryRun = args.Any(argument => IsFlag(argument, "--dry-run", "-n"));
bool assumeYes = args.Any(argument => IsFlag(argument, "--yes", "-y"));
bool showHelp = args.Any(argument => IsFlag(argument, "--help", "-h", "/?"));

// Шлях — це перший аргумент, який не починається з дефіса (ключі починаються з «-»).
string? folderArgument = args.FirstOrDefault(argument => !argument.StartsWith('-'));

PrintBanner();

if (showHelp)
{
    PrintHelp();
    return;
}

// ── Вибір папки для роботи ────────────────────────────────────────────────────
string downloadsFolder;
bool runningInDemoMode = folderArgument is null;

if (runningInDemoMode)
{
    // ДЕМО-РЕЖИМ. Працюємо з папкою demo/Downloads всередині робочої директорії проєкту.
    // Environment.CurrentDirectory — робоча папка процесу (у Rider це папка проєкту).
    string demoRoot = Path.Combine(Environment.CurrentDirectory, "demo");

    Console.WriteLine("Демо-режим: зараз буде створено демонстраційну папку з різними файлами.");
    Console.WriteLine("(жодні ваші справжні файли не використовуються)\n");

    try
    {
        downloadsFolder = DemoDownloadsBuilder.Build(demoRoot);
    }
    catch (IOException ex)
    {
        // Наприклад, на місці демо-папки лежить чужа папка без нашої «печатки» —
        // у такому разі DemoDownloadsBuilder відмовляється щось видаляти.
        Console.WriteLine($"Демо-папку підготувати не вдалося: {ex.Message}");
        return;
    }

    Console.WriteLine($"Демо-папку підготовлено: {downloadsFolder}");
    PrintFolderTree(downloadsFolder, "Стан ДО сортування");
}
else
{
    downloadsFolder = folderArgument!;

    // Перевіряємо папку ще до запитання — щоб не питати підтвердження даремно.
    if (!Directory.Exists(downloadsFolder))
    {
        Console.WriteLine($"Помилка: папки не існує — {downloadsFolder}");
        return;
    }

    // ── Підтвердження для РЕАЛЬНОЇ папки ────────────────────────────────────────
    // Програма пересуває файли, тому без явної згоди користувача нічого не робимо.
    // У режимі dry-run підтвердження не потрібне: жоден файл не змінює місця,
    // тому питати нема про що (і працює це навіть там, де ввід недоступний).
    if (!assumeYes && !dryRun)
    {
        if (Console.IsInputRedirected)
        {
            // Ввід перенаправлено — запитати неможливо, тому безпечно відмовляємось.
            Console.WriteLine("Ввід недоступний для підтвердження. Додайте --yes (погодитись) або --dry-run (пробний запуск).");
            return;
        }

        Console.WriteLine($"Увага: програма ПЕРЕМІСТИТЬ файли у папці:\n  {Path.GetFullPath(downloadsFolder)}\n");
        Console.Write("Продовжити? Введіть «y» для згоди, будь-що інше — скасує роботу: ");

        string? answer = Console.ReadLine();

        if (answer is null || !answer.Trim().Equals("y", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Скасовано. Нічого не змінено. (Підказка: щоб побачити план, додайте --dry-run.)");
            return;
        }

        Console.WriteLine();
    }
}

// ── Сама робота ───────────────────────────────────────────────────────────────
// Логіку винесено в окремий клас: Program відповідає лише за діалог із користувачем
// і за виклик потрібних частин. Такий поділ робить код читабельним і придатним для тестів.
DownloadFolderSorter sorter = new(Console.Out, dryRun);

SortingReport report;

try
{
    report = sorter.Sort(downloadsFolder);
}
catch (DirectoryNotFoundException ex)
{
    // Ситуація, коли папку видалили вже після наших перевірок.
    Console.WriteLine($"Папку не знайдено: {ex.Message}");
    return;
}
catch (UnauthorizedAccessException ex)
{
    Console.WriteLine($"Немає доступу до папки: {ex.Message}");
    return;
}
catch (IOException ex)
{
    Console.WriteLine($"Помилка роботи з файловою системою: {ex.Message}");
    return;
}

// ── Підсумок у консоль ────────────────────────────────────────────────────────
PrintConsoleSummary(report);

// ── Збереження звіту у файл ───────────────────────────────────────────────────
// Звіт пишеться навіть у режимі dry-run: «план сортування» — теж корисний документ.
string reportPath = ReportWriter.Write(report, Console.Out);

if (runningInDemoMode)
{
    PrintFolderTree(report.SourceFolder, "Стан ПІСЛЯ сортування");

    Console.WriteLine("\nЩо подивитися далі:");
    Console.WriteLine($"  • самі файли    → {report.SourceFolder}");
    Console.WriteLine($"  • текст звіту   → {reportPath}");
    Console.WriteLine("  • план без змін → dotnet run -- --dry-run");
    Console.WriteLine("  • власна папка  → dotnet run -- /шлях/до/папки --dry-run");
}

Console.WriteLine("\nГотово! Нехай файли живуть у порядку, а настрій буде файним 🙂");

// ─────────────────────────────────────────────────────────────────────────────
// Локальні функції
// ─────────────────────────────────────────────────────────────────────────────

static bool IsFlag(string argument, params string[] variants)
{
    // Порівняння без урахування регістру: "--DRY-RUN" теж спрацює.
    return variants.Any(variant => argument.Equals(variant, StringComparison.OrdinalIgnoreCase));
}

static void PrintBanner()
{
    Console.WriteLine("╔══════════════════════════════════════════════════════════════════════╗");
    Console.WriteLine("║   ЗАВДАННЯ 1. РОЗУМНИЙ СОРТУВАЛЬНИК ПАПКИ «ЗАВАНТАЖЕННЯ»            ║");
    Console.WriteLine("║   файли → підпапки за розширенням + звіт у файл · .NET 8             ║");
    Console.WriteLine("╚══════════════════════════════════════════════════════════════════════╝");
    Console.WriteLine();
}

static void PrintHelp()
{
    Console.WriteLine("Використання:");
    Console.WriteLine("  SmartDownloadsSorter [папка] [ключі]");
    Console.WriteLine();
    Console.WriteLine("Аргументи:");
    Console.WriteLine("  папка           Папка, яку сортуємо. Не вказано — працює демо-папка demo/Downloads.");
    Console.WriteLine();
    Console.WriteLine("Ключі:");
    Console.WriteLine("  -n, --dry-run   Пробний запуск: показати план, нічого не переміщати.");
    Console.WriteLine("  -y, --yes       Не питати підтвердження для реальної папки.");
    Console.WriteLine("  -h, --help      Ця довідка.");
    Console.WriteLine();
    Console.WriteLine("Приклади:");
    Console.WriteLine("  dotnet run --project SmartDownloadsSorter -- --dry-run");
    Console.WriteLine("  dotnet run --project SmartDownloadsSorter -- ~/Завантаження --dry-run");
}

static void PrintConsoleSummary(SortingReport report)
{
    // У пробному запуску нічого не переміщалося — формулювання має це відображати.
    string movedLabel = report.DryRun ? "Буде переміщено    " : "Переміщено файлів  ";

    Console.WriteLine("\n─── ПІДСУМОК ───────────────────────────────────────────────────────────────");
    Console.WriteLine($"  Проскановано файлів : {report.ScannedFiles}");
    Console.WriteLine($"  {movedLabel} : {report.Moved.Count}  ({SizeFormatter.Format(report.TotalBytesMoved)})");
    Console.WriteLine($"  Перейменовано       : {report.RenamedCount} (через конфлікт імен)");
    Console.WriteLine($"  Пропущено           : {report.Skipped.Count}");
    Console.WriteLine($"  Помилок             : {report.Errors.Count}");
    Console.WriteLine($"  Тривалість          : {report.Elapsed.TotalMilliseconds:F0} мс");

    List<CategorySummary> summaries = report.GetSummaries();

    if (summaries.Count > 0)
    {
        Console.WriteLine("\n  Розкладка по підпапках:");

        foreach (CategorySummary summary in summaries)
        {
            // Простий «стовпчиковий» індикатор — одразу видно, яких файлів найбільше.
            string bar = new string('#', Math.Min(summary.FilesCount, 20));

            Console.WriteLine(
                $"    {summary.FolderName,-11} {summary.FilesCount,3} шт.  {SizeFormatter.Format(summary.TotalBytes),9}  {bar}");
        }
    }

    if (report.Skipped.Count > 0)
    {
        Console.WriteLine("\n  Пропущено:");

        foreach (SkippedRecord skipped in report.Skipped)
        {
            Console.WriteLine($"    {skipped.FileName} — {skipped.Reason}");
        }
    }

    if (report.Errors.Count > 0)
    {
        Console.WriteLine("\n  Помилки:");

        foreach (ErrorRecord error in report.Errors)
        {
            Console.WriteLine($"    {error.FileName} — {error.Message}");
        }
    }
}

/// <summary>
/// Показує структуру папки: файли в корені та підпапки з кількістю файлів у них.
/// Тут демонструються Directory.GetFiles / Directory.GetDirectories та LINQ (OrderBy, Take).
/// </summary>
static void PrintFolderTree(string folder, string title)
{
    Console.WriteLine($"\n─── {title}: {folder} ───");

    string[] filesInRoot = Directory.GetFiles(folder);

    Console.WriteLine($"  [файлів у корені: {filesInRoot.Length}]");

    // Показуємо не більше 5 файлів, щоб вивід не «розповзався».
    foreach (string file in filesInRoot.OrderBy(Path.GetFileName).Take(5))
    {
        Console.WriteLine($"    • {Path.GetFileName(file)}");
    }

    if (filesInRoot.Length > 5)
    {
        Console.WriteLine($"    • ... і ще {filesInRoot.Length - 5}");
    }

    foreach (string subfolder in Directory.GetDirectories(folder).OrderBy(Path.GetFileName))
    {
        // SearchOption.AllDirectories — рахуємо файли і у вкладених папках.
        int count = Directory.GetFiles(subfolder, "*", SearchOption.AllDirectories).Length;

        Console.WriteLine($"    📁 {Path.GetFileName(subfolder)}/  — файлів: {count}");
    }
}
