namespace SmartDownloadsSorter;

/// <summary>
/// Створює демонстраційну папку «Завантаження» з різними файлами.
///
/// Навіщо це потрібно: програма, яка переміщує файли, має бути безпечною.
/// Замість того щоб чіпати справжню папку користувача (що могло б завдати шкоди),
/// за замовчуванням вона працює у власній пісочниці:
/// <c>&lt;поточна папка&gt;/demo/Downloads</c>.
///
/// Приклад навмисно містить складні випадки:
///   • розширення у різному регістрі ("screenshot.PNG");
///   • файл без розширення взагалі;
///   • порожній файл (0 байт);
///   • прихований файл (ім'я починається з крапки);
///   • кирилицю в імені файлу;
///   • заздалегідь створені файли у підпапках, щоб спровокувати конфлікт імен;
///   • «чужу» підпапку з важливими файлами, якої сортувальник торкатися не повинен.
/// </summary>
public static class DemoDownloadsBuilder
{
    /// <summary>
    /// Файл-«печатка», який ми самі кладемо у свою демо-папку. За ним програма
    /// впізнає ВЛАСНУ пісочницю і може безпечно її перестворити.
    /// </summary>
    private const string MarkerFileName = ".sandbox-of-smart-downloads-sorter";

    /// <summary>
    /// Створює демо-папку З НУЛЯ і повертає її шлях.
    ///
    /// Чому «з нуля»: інакше другий запуск починався б не з тих самих умов —
    /// файли вже лежали б у підпапках, а конфлікти імен множилися б
    /// («photo (2).jpg», «photo (3).jpg»). Демонстрація має бути повторюваною:
    /// один і той самий вхід → один і той самий результат.
    /// </summary>
    public static string Build(string demoRoot)
    {
        string downloads = Path.Combine(demoRoot, "Downloads");

        ResetSandbox(downloads);
        Directory.CreateDirectory(downloads);

        // Ставимо «печатку» — з цієї миті папка належить програмі, і наступний
        // запуск має право її прибрати.
        File.WriteAllText(Path.Combine(downloads, MarkerFileName),
            "Демонстраційна папка програми SmartDownloadsSorter. Її вміст можна видаляти — програма створить його наново.",
            Utf8WithoutBom);

        // ── Файли в корені папки: саме їх і сортуватиме програма ───────────────────
        CreateFile(downloads, "photo.jpg", FakeJpegContent("Фото з відпустки"));
        CreateFile(downloads, "screenshot.PNG", FakeJpegContent("Знімок екрана"));
        CreateFile(downloads, "vacation.jpeg", FakeJpegContent("Ще одне фото"));

        CreateFile(downloads, "resume.pdf", FakePdfContent("Резюме"));
        CreateFile(downloads, "zvit.docx", "Документ Word: звіт за грудень (демо-вміст).");
        CreateFile(downloads, "notes.txt", "Швидкі нотатки: купити молоко, закінчити ДЗ із С#.");
        CreateFile(downloads, "data.csv", "name,age\nІван,20\nОксана,19\n");
        CreateFile(downloads, "presentation.pptx", "Демо-презентація: 12 слайдів про двовимірні масиви.");
        CreateFile(downloads, "український_звіт.txt", "Файл із кирилицею в імені — перевірка роботи з Unicode.");

        CreateFile(downloads, "song.mp3", FakeBinaryContent("MP3", 4096));
        CreateFile(downloads, "track.flac", FakeBinaryContent("FLAC", 8192));

        CreateFile(downloads, "movie.mp4", FakeBinaryContent("MP4", 65536));
        CreateFile(downloads, "clip.mkv", FakeBinaryContent("MKV", 32768));

        CreateFile(downloads, "archive.zip", FakeBinaryContent("ZIP", 2048));
        CreateFile(downloads, "backup.7z", FakeBinaryContent("7Z", 1536));

        CreateFile(downloads, "setup.exe", FakeBinaryContent("EXE", 10240));
        CreateFile(downloads, "app.apk", FakeBinaryContent("APK", 5120));

        CreateFile(downloads, "program.cs", "// Демо-файл із кодом\nConsole.WriteLine(\"Привіт!\");\n");
        CreateFile(downloads, "index.html", "<!DOCTYPE html><html><body>Демо-сторінка</body></html>");

        // Файл зовсім без розширення — поїде у категорію Other.
        CreateFile(downloads, "file_without_extension", "У цього файлу немає розширення.");

        // Порожній файл (0 байт) — перевірка, що програма не спіткнеться на нулі.
        CreateFile(downloads, "empty_document.pdf", string.Empty);

        // Прихований файл — має бути пропущений і потрапити у відповідний розділ звіту.
        CreateFile(downloads, ".hidden_bonus_config", "Цей файл сортувальник має залишити на місці.");

        // ── Заздалегідь створені конфлікти імен ────────────────────────────────────
        // У папці Images уже є photo.jpg, а в Music — song.mp3.
        // Отже, однойменні файли з кореня отримають нові імена: "photo (1).jpg" і "song (1).mp3".
        CreateFile(Path.Combine(downloads, "Images"), "photo.jpg", FakeJpegContent("Старе фото, яке вже лежало в Images"));

        // song.mp3 у Music вирішили не створювати, щоб показати обидва випадки:
        // конфлікт (photo.jpg) і звичайне переміщення (track.flac).

        // ── «Чужа» підпапка, яку програма не повинна чіпати ────────────────────────
        // Переконуємося, що сортувальник працює лише з файлами в корені
        // і не залазить у вкладені папки користувача.
        string importantFolder = Path.Combine(downloads, "MyImportantFolder");
        Directory.CreateDirectory(importantFolder);
        CreateFile(importantFolder, "secret.txt", "Цей файл у підпапці — його не можна переміщати.");
        CreateFile(importantFolder, "photo.jpg", "Ще одне фото, але в підпапці — його теж не чіпаємо.");

        return downloads;
    }

    /// <summary>
    /// Прибирає попередню демо-папку, якщо вона справді наша.
    ///
    /// Обережність тут не зайва: видалення папки — незворотна дія. Тому видаляємо
    /// ЛИШЕ ту папку, у якій лежить наш маркер. Якщо маркера немає, у папці можуть
    /// бути чужі файли — тоді нічого не чіпаємо, а чесно повідомляємо про це.
    /// </summary>
    /// <exception cref="IOException">Папка існує, але не має нашого маркера.</exception>
    private static void ResetSandbox(string downloads)
    {
        if (!Directory.Exists(downloads))
        {
            return;
        }

        if (!File.Exists(Path.Combine(downloads, MarkerFileName)))
        {
            throw new IOException(
                $"Папка «{downloads}» існує, але не схожа на демонстраційну (немає файла «{MarkerFileName}»). " +
                "Щоб не втратити ваші файли, програма не торкається цієї папки. " +
                "Перейменуйте або приберіть її — і запустіть програму знову.");
        }

        // recursive: true — видаляємо папку разом з усім вмістом, включно з підпапками.
        Directory.Delete(downloads, recursive: true);
    }

    /// <summary>
    /// UTF-8 БЕЗ BOM. Різниця помітна на практиці: <c>Encoding.UTF8</c> у .NET додає
    /// на початок файлу три службові байти (BOM), тому «порожній» файл важив би 3 байти,
    /// а не 0. Для файлів, які ми створюємо заради демонстрації розмірів, це важливо.
    /// </summary>
    private static readonly System.Text.UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Створює файл із текстовим вмістом у UTF-8 (без BOM).</summary>
    private static void CreateFile(string folder, string fileName, string content)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, fileName), content, Utf8WithoutBom);
    }

    /// <summary>Імітація двійкового файлу: пишемо «сирі» байти, а не текст.</summary>
    private static void CreateFile(string folder, string fileName, byte[] content)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, fileName), content);
    }

    /// <summary>Створює масив байтів заданого розміру із заповненою «шапкою».</summary>
    private static byte[] FakeBinaryContent(string kind, int totalBytes)
    {
        byte[] bytes = new byte[totalBytes];
        byte[] header = System.Text.Encoding.ASCII.GetBytes($"{kind}-DEMO-FILE");

        Array.Copy(header, bytes, Math.Min(header.Length, bytes.Length));

        // Заповнюємо решту псевдовипадковими байтами. Зерно (seed) рахуємо від назви типу
        // файлу — тоді «ZIP» завжди дає той самий уміст, і демонстрація повторювана.
        // (Використовувати тут string.GetHashCode() не можна: у сучасному .NET це значення
        // різне у кожному запуску процесу, тому вміст «стрибав» би від запуску до запуску.)
        int seed = 17;

        foreach (char symbol in kind)
        {
            seed = (seed * 31) + symbol;
        }

        Random random = new(seed);

        for (int i = header.Length; i < bytes.Length; i++)
        {
            bytes[i] = (byte)random.Next(0, 256);
        }

        return bytes;
    }

    /// <summary>Імітація JPEG: справжня «магія» формату на початку + трохи даних.</summary>
    private static byte[] FakeJpegContent(string comment)
    {
        byte[] header = { 0xFF, 0xD8, 0xFF, 0xE0 }; // початок JPEG
        byte[] text = System.Text.Encoding.UTF8.GetBytes($"/* {comment} */ DEMO-IMAGE-DATA");
        byte[] result = new byte[header.Length + text.Length + 512];

        Array.Copy(header, result, header.Length);
        Array.Copy(text, 0, result, header.Length, text.Length);

        return result;
    }

    /// <summary>Імітація PDF: сигнатура %PDF-1.4 та трохи «вмісту».</summary>
    private static byte[] FakePdfContent(string title)
    {
        string content = $"%PDF-1.4\n% Демо-PDF: {title}\n%%EOF\n";
        return System.Text.Encoding.UTF8.GetBytes(content);
    }
}
