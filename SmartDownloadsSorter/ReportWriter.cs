using System.Text;
using FileHomework.Shared;

namespace SmartDownloadsSorter;

/// <summary>
/// Запис звіту про сортування у текстовий файл.
///
/// Куди саме пишеться звіт: у підпапку <c>_reports</c> всередині папки, яку ми сортували.
/// Чому не в саму папку завантажень: тоді звіт (файл .txt) при наступному запуску
/// потрапив би у категорію Documents і «поїхав» разом з іншими файлами — вийшла б плутанина.
/// Окрема службова папка з префіксом «_» сортується в самому кінці алфавіту й добре помітна.
///
/// Технічна частина: використовується <see cref="StreamWriter"/> — потоковий запис,
/// який автоматично скидає дані на диск після завершення блоку <c>using</c>.
/// </summary>
public static class ReportWriter
{
    /// <summary>Службова підпапка для звітів.</summary>
    public const string ReportsFolderName = "_reports";

    /// <summary>
    /// Зберігає звіт у файл і повертає його повний шлях.
    /// </summary>
    /// <param name="report">Результат сортування.</param>
    /// <param name="log">Куди написати повідомлення «звіт збережено».</param>
    public static string Write(SortingReport report, TextWriter log)
    {
        string reportsFolder = Path.Combine(report.SourceFolder, ReportsFolderName);
        Directory.CreateDirectory(reportsFolder);

        // Ім'я файлу звіту містить дату й час — можна запускати програму щодня,
        // і старі звіти не перетиратимуться.
        // У режимі dry-run це не звіт, а ПЛАН: жоден файл не рухався, тому й назва інша.
        string prefix = report.DryRun ? "sorting-plan" : "sorting-report";
        string fileName = $"{prefix}-{report.StartedAt:yyyy-MM-dd_HH-mm-ss}.txt";
        string reportPath = Path.Combine(reportsFolder, fileName);

        // using гарантує, що потік буде закрито, а буфер — записано на диск,
        // навіть якщо всередині станеться помилка.
        // append: false — файл щоразу створюється заново (ім'я унікальне за часом).
        // Encoding.UTF8 — щоб український текст читався у будь-якому редакторі.
        using (StreamWriter writer = new(reportPath, append: false, Encoding.UTF8))
        {
            WriteContent(writer, report);
        }

        log.WriteLine(report.DryRun
            ? $"\nПлан сортування збережено у файл: {reportPath}"
            : $"\nЗвіт збережено у файл: {reportPath}");

        return reportPath;
    }

    /// <summary>Формує весь текст звіту.</summary>
    private static void WriteContent(TextWriter writer, SortingReport report)
    {
        const string equalLine = "══════════════════════════════════════════════════════════════════";

        writer.WriteLine(equalLine);
        writer.WriteLine(report.DryRun
            ? "  ПЛАН СОРТУВАННЯ ПАПКИ «ЗАВАНТАЖЕННЯ» (пробний запуск)"
            : "  ЗВІТ ПРО СОРТУВАННЯ ПАПКИ «ЗАВАНТАЖЕННЯ»");
        writer.WriteLine(equalLine);

        // ── Загальні відомості про запуск ──────────────────────────────────────────
        writer.WriteLine($"Дата й час запуску  : {report.StartedAt:yyyy-MM-dd HH:mm:ss}");
        writer.WriteLine($"Папка-джерело       : {report.SourceFolder}");
        writer.WriteLine($"Режим роботи        : {(report.DryRun
            ? "ПРОБНИЙ ЗАПУСК (dry-run) — файли НЕ переміщалися"
            : "реальне переміщення файлів")}");
        writer.WriteLine($"Тривалість          : {report.Elapsed.TotalMilliseconds:F0} мс");
        writer.WriteLine($"Проскановано файлів : {report.ScannedFiles}");
        writer.WriteLine();

        // ── Підсумок по категоріях ─────────────────────────────────────────────────
        writer.WriteLine("─── ПІДСУМОК ЗА КАТЕГОРІЯМИ " + new string('─', 40));

        List<CategorySummary> summaries = report.GetSummaries();

        if (summaries.Count == 0)
        {
            writer.WriteLine("  (жоден файл не було переміщено — у папці немає файлів, які потребують сортування)");
        }
        else
        {
            // PadRight добиває рядок пробілами до потрібної ширини — так таблиця виглядає рівно.
            writer.WriteLine($"  {"Підпапка",-12} {"Призначення",-46} {"Файлів",7} {"Обсяг",10}");

            foreach (CategorySummary summary in summaries)
            {
                string description = FileCategories.Describe(summary.FolderName);

                // Якщо опис задовгий — обрізаємо, щоб не ламати таблицю.
                if (description.Length > 44)
                {
                    description = description[..41] + "...";
                }

                writer.WriteLine(
                    $"  {summary.FolderName,-12} {description,-46} {summary.FilesCount,7} {SizeFormatter.Format(summary.TotalBytes),10}");
            }

            writer.WriteLine($"  {new string('─', 76)}");
            writer.WriteLine(
                $"  {"РАЗОМ",-12} {"",-46} {report.Moved.Count,7} {SizeFormatter.Format(report.TotalBytesMoved),10}");
            writer.WriteLine($"  З них отримали нове ім'я (конфлікт імен): {report.RenamedCount}");
        }

        writer.WriteLine();

        // ── Детальний список переміщених файлів ────────────────────────────────────
        // У режимі dry-run файли ще не рухалися, тому й заголовок інший — щоб нікого
        // не ввести в оману, ніби роботу вже виконано.
        writer.WriteLine(report.DryRun
            ? "─── ФАЙЛИ, ЯКІ БУДЕ ПЕРЕМІЩЕНО " + new string('─', 46)
            : "─── ПЕРЕМІЩЕНІ ФАЙЛИ " + new string('─', 52));

        if (report.Moved.Count == 0)
        {
            writer.WriteLine("  немає");
        }
        else
        {
            foreach (CategorySummary summary in summaries)
            {
                writer.WriteLine($"\n  [{summary.FolderName}] — {summary.FilesCount} шт., {SizeFormatter.Format(summary.TotalBytes)}");

                foreach (MoveRecord record in report.GetMovedInCategory(summary.FolderName))
                {
                    string renamedNote = record.Renamed
                        ? $"   ← було «{record.FileName}», ім'я змінено, щоб не перезаписати наявний файл"
                        : string.Empty;

                    writer.WriteLine(
                        $"    {record.NewFileName,-35} {SizeFormatter.Format(record.SizeBytes),10}{renamedNote}");
                }
            }
        }

        writer.WriteLine();

        // ── Пропущені файли ────────────────────────────────────────────────────────
        writer.WriteLine("─── ПРОПУЩЕНІ ФАЙЛИ " + new string('─', 53));

        if (report.Skipped.Count == 0)
        {
            writer.WriteLine("  немає");
        }
        else
        {
            foreach (SkippedRecord record in report.Skipped)
            {
                writer.WriteLine($"  {record.FileName,-35} {record.Reason}");
            }
        }

        writer.WriteLine();

        // ── Помилки ────────────────────────────────────────────────────────────────
        writer.WriteLine("─── ПОМИЛКИ " + new string('─', 61));

        if (report.Errors.Count == 0)
        {
            writer.WriteLine("  немає — усі файли оброблено успішно");
        }
        else
        {
            foreach (ErrorRecord record in report.Errors)
            {
                writer.WriteLine($"  {record.FileName,-35} {record.Message}");
            }

            writer.WriteLine();
            writer.WriteLine("  Порада: якщо файл зайнятий іншою програмою — закрийте її та запустіть сортувальник ще раз.");
        }

        writer.WriteLine();

        // ── Корисні поради в кінці звіту ───────────────────────────────────────────
        writer.WriteLine("─── ЯК ПРАЦЮЄ СОРТУВАЛЬНИК " + new string('─', 47));
        writer.WriteLine("  • Файли переміщуються за розширенням: .jpg → Images, .pdf → Documents, .mp3 → Music тощо.");
        writer.WriteLine("  • Якщо у підпапці вже є файл із таким ім'ям, до назви додається номер: photo (1).jpg.");
        writer.WriteLine("  • Обробляються лише файли в корені папки; вміст підпапок не чіпається.");
        writer.WriteLine("  • Приховані файли (ім'я з крапки або атрибут Hidden) залишаються на місці.");
        writer.WriteLine("  • Пробний запуск (--dry-run) нічого не змінює — зручно перевірити план перед роботою.");
        writer.WriteLine();
        writer.WriteLine(equalLine);
        writer.WriteLine($"  Звіт створено програмою SmartDownloadsSorter · {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        writer.WriteLine(equalLine);
    }
}
