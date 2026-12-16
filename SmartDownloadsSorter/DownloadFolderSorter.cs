using System.Diagnostics;
using FileHomework.Shared;

namespace SmartDownloadsSorter;

/// <summary>
/// Серце програми: сканує папку завантажень і розкладає файли по підпапках-категоріях.
///
/// Використані можливості роботи з файловою системою:
///   • Directory.Exists / Directory.GetFiles — перелік вмісту папки;
///   • Path.GetFileName / Path.GetExtension / Path.Combine — «складання» шляхів;
///   • Directory.CreateDirectory — створення підпапки (не падає, якщо вона вже є);
///   • File.Exists / File.GetAttributes / new FileInfo(...).Length — метадані файлу;
///   • File.Move — власне переміщення;
///   • try/catch навколо кожного файлу — одна проблемна позиція не зриває всю роботу.
/// </summary>
public sealed class DownloadFolderSorter
{
    /// <summary>Куди виводити «живий» прогрес роботи (зазвичай це консоль).</summary>
    private readonly TextWriter _log;

    /// <summary>true — нічого не переміщаємо, лише показуємо, що було б зроблено.</summary>
    private readonly bool _dryRun;

    /// <param name="log">Приймач повідомлень про прогрес.</param>
    /// <param name="dryRun">Пробний запуск: файли залишаються на місці.</param>
    public DownloadFolderSorter(TextWriter log, bool dryRun)
    {
        _log = log;
        _dryRun = dryRun;
    }

    /// <summary>
    /// Сортує файли у вказаній папці та повертає звіт про виконану роботу.
    /// </summary>
    /// <param name="sourceFolder">Папка, яку сортуємо (наприклад, папка «Завантаження»).</param>
    /// <returns>Заповнений <see cref="SortingReport"/>.</returns>
    /// <exception cref="DirectoryNotFoundException">Папки не існує.</exception>
    /// <exception cref="ArgumentException">Шлях порожній.</exception>
    public SortingReport Sort(string sourceFolder)
    {
        // ── Крок 1. Перевірка вхідних даних ────────────────────────────────────────
        // Перевіряти умови на вході дешево, а помилка з порожнім шляхом
        // перетворилася б на загадковий виняток десь у глибині.
        if (string.IsNullOrWhiteSpace(sourceFolder))
        {
            throw new ArgumentException("Шлях до папки не може бути порожнім.", nameof(sourceFolder));
        }

        if (!Directory.Exists(sourceFolder))
        {
            throw new DirectoryNotFoundException($"Папки не існує: {sourceFolder}");
        }

        // Path.GetFullPath перетворює відносний шлях ("demo/Downloads") в абсолютний.
        // Це важливо, бо далі ми порівнюватимемо шляхи та писатимемо їх у звіт.
        string fullSourceFolder = Path.GetFullPath(sourceFolder);

        SortingReport report = new()
        {
            SourceFolder = fullSourceFolder,
            StartedAt = DateTime.Now,
            DryRun = _dryRun,
        };

        // Stopwatch — зручний спосіб виміряти тривалість роботи без DateTime.Now.
        Stopwatch stopwatch = Stopwatch.StartNew();

        // ── Крок 2. Отримуємо СПИСОК файлів і лише потім починаємо їх рухати ───────
        // Це дуже важливий момент. Якби ми перебирали файли безпосередньо під час
        // переміщення (наприклад, через Directory.EnumerateFiles у foreach),
        // ми б змінювали колекцію просто в процесі її перебору.
        // Directory.GetFiles спершу повертає готовий масив — працювати з ним безпечно.
        //
        // SearchOption.TopDirectoryOnly = лише файли в корені папки, без заходу в підпапки.
        // Саме тому вже посортовані файли (Images/…, Music/…) не переміщаються вдруге.
        string[] files = Directory.GetFiles(fullSourceFolder, "*", SearchOption.TopDirectoryOnly);

        // Сортуємо імена, щоб звіт щоразу виходив однаковим — так набагато легше
        // порівнювати результати двох запусків.
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);

        report.ScannedFiles = files.Length;

        // ── Крок 3. «Заброньовані» шляхи призначення ───────────────────────────────
        // Навіщо це потрібно: у режимі dry-run файли реально не створюються, тому
        // перевірка File.Exists не побачить, що два файли хочуть в одну й ту саму ціль.
        // Тримаємо множину вже «зайнятих» шляхів і перевіряємо її разом із диском.
        HashSet<string> reservedDestinations = new(StringComparer.OrdinalIgnoreCase);

        _log.WriteLine($"Сканую: {fullSourceFolder}");
        _log.WriteLine($"Знайдено файлів: {files.Length}");
        _log.WriteLine(_dryRun
            ? "Режим: ПРОБНИЙ ЗАПУСК (dry-run) — файли нікуди не переміщуються.\n"
            : "Режим: реальне переміщення файлів.\n");

        // ── Крок 4. Обробляємо кожен файл ──────────────────────────────────────────
        foreach (string sourcePath in files)
        {
            string fileName = Path.GetFileName(sourcePath);

            // 4.1. Службові та приховані файли не чіпаємо (див. метод нижче).
            if (ShouldSkip(fileName, sourcePath, out string? skipReason))
            {
                report.Skipped.Add(new SkippedRecord(fileName, skipReason!));
                _log.WriteLine($"  пропущено: {fileName} — {skipReason}");
                continue;
            }

            // 4.2. Визначаємо категорію за розширенням.
            string categoryFolder = FileCategories.FolderForFileName(fileName);
            string targetFolder = Path.Combine(fullSourceFolder, categoryFolder);

            // 4.3. Обробка одного файлу в try/catch: помилка на цьому файлі не повинна
            //      зупиняти сортування решти. Це типовий підхід для масових файлових операцій.
            try
            {
                long sizeBytes = new FileInfo(sourcePath).Length;

                if (!_dryRun)
                {
                    // CreateDirectory створює папку разом з усіма батьківськими,
                    // а якщо папка вже існує — просто нічого не робить (жодних винятків).
                    Directory.CreateDirectory(targetFolder);
                }

                // 4.4. Знаходимо вільне ім'я у цільовій папці.
                string destinationPath = ResolveUniqueDestination(targetFolder, fileName, reservedDestinations);
                string newFileName = Path.GetFileName(destinationPath);

                if (!_dryRun)
                {
                    // File.Move не перезаписує наявний файл: якщо ціль існує, буде IOException.
                    // Саме тому ми заздалегідь підібрали унікальне ім'я.
                    File.Move(sourcePath, destinationPath);
                }

                report.Moved.Add(new MoveRecord(fileName, categoryFolder, newFileName, sizeBytes));

                string note = newFileName == fileName ? string.Empty : "  ← ім'я змінено, щоб не перезаписати наявний файл";
                _log.WriteLine($"  {fileName}  →  {categoryFolder}/{newFileName}  ({SizeFormatter.Format(sizeBytes)}){note}");
            }
            catch (UnauthorizedAccessException ex)
            {
                // Немає прав на читання/запис у цю папку або файл позначено «лише для читання».
                report.Errors.Add(new ErrorRecord(fileName, $"немає доступу: {ex.Message}"));
                _log.WriteLine($"  ПОМИЛКА: {fileName} — немає доступу");
            }
            catch (IOException ex)
            {
                // Файл зайнятий іншою програмою, диск переповнений, файл зник тощо.
                report.Errors.Add(new ErrorRecord(fileName, $"помилка вводу/виводу: {ex.Message}"));
                _log.WriteLine($"  ПОМИЛКА: {fileName} — {ex.Message}");
            }
        }

        stopwatch.Stop();
        report.Elapsed = stopwatch.Elapsed;

        return report;
    }

    /// <summary>
    /// Чи треба пропустити цей файл (приховані та службові файли).
    /// </summary>
    private static bool ShouldSkip(string fileName, string fullPath, out string? reason)
    {
        // Крапка на початку — «прихований» файл у стилі Linux/macOS (.DS_Store, .gitignore).
        // На Linux .NET не позначає такі файли атрибутом Hidden, тому перевіряємо ім'я.
        // Це також захищає від спроб «перемістити» щойно створені тимчасові файли програм.
        if (fileName.StartsWith('.'))
        {
            reason = "прихований файл (ім'я починається з крапки)";
            return true;
        }

        // Атрибут Hidden у Windows. На Linux працює лише для файлів, де його явно виставлено.
        FileAttributes attributes = File.GetAttributes(fullPath);

        if ((attributes & FileAttributes.Hidden) != 0)
        {
            reason = "файл має атрибут Hidden";
            return true;
        }

        // Можна було б пропускати й системні файли (System) — це завдання для самостійної роботи.

        reason = null;
        return false;
    }

    /// <summary>
    /// Повертає повний шлях, за яким можна безпечно розмістити файл.
    /// Якщо ім'я вже зайняте — додає номер: "photo.jpg" → "photo (1).jpg" → "photo (2).jpg".
    /// </summary>
    /// <param name="targetFolder">Папка призначення.</param>
    /// <param name="fileName">Бажане ім'я файлу.</param>
    /// <param name="reservedDestinations">Шляхи, вже «зайняті» під час цього запуску.</param>
    private static string ResolveUniqueDestination(
        string targetFolder,
        string fileName,
        HashSet<string> reservedDestinations)
    {
        string candidate = Path.Combine(targetFolder, fileName);

        if (!IsTaken(candidate, reservedDestinations))
        {
            reservedDestinations.Add(candidate);
            return candidate;
        }

        // Ім'я зайняте — розбираємо його на «основу» та «розширення»,
        // щоб номер став ПЕРЕД розширенням: "photo (1).jpg", а не "photo.jpg (1)".
        string baseName = Path.GetFileNameWithoutExtension(fileName);
        string extension = Path.GetExtension(fileName);

        // Нескінченний цикл із лічильником: шукаємо перший вільний номер.
        // Вихід із циклу гарантований — імена з більшим номером рано чи пізно вільні.
        for (int counter = 1; ; counter++)
        {
            string numberedName = $"{baseName} ({counter}){extension}";
            candidate = Path.Combine(targetFolder, numberedName);

            if (!IsTaken(candidate, reservedDestinations))
            {
                reservedDestinations.Add(candidate);
                return candidate;
            }

            // Запобіжник від нескінченного циклу на якомусь зовсім дивному випадку.
            if (counter > 10_000)
            {
                throw new IOException($"Не вдалося підібрати вільне ім'я для «{fileName}»: зайнято понад 10000 варіантів.");
            }
        }
    }

    /// <summary>
    /// Чи зайнятий шлях: або вже зарезервований у цьому запуску, або реально існує на диску
    /// (файл або папка — папка теж заважає створити файл із таким ім'ям).
    /// </summary>
    private static bool IsTaken(string path, HashSet<string> reservedDestinations)
    {
        return reservedDestinations.Contains(path) || File.Exists(path) || Directory.Exists(path);
    }
}
