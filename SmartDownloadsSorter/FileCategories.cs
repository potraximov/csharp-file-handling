namespace SmartDownloadsSorter;

/// <summary>
/// Опис однієї категорії файлів: як називається підпапка, які розширення до неї належать
/// і як цю категорію пояснити людині у звіті.
/// </summary>
/// <param name="FolderName">Назва підпапки, яка створиться у папці завантажень (наприклад, "Images").</param>
/// <param name="Description">Людський опис категорії для звіту.</param>
/// <param name="Extensions">Розширення БЕЗ крапки, завжди в нижньому регістрі (наприклад, "jpg").</param>
public sealed record FileCategory(string FolderName, string Description, string[] Extensions);

/// <summary>
/// Довідник категорій: єдине місце, де описано «що куди складати».
///
/// Ключова ідея: розширення — це рядок, тому для швидкого пошуку будуємо
/// зворотний словник «розширення → назва підпапки» один раз при старті програми.
/// Пошук у словнику виконується за O(1), тоді як перебір усіх категорій щоразу був би O(n).
/// </summary>
public static class FileCategories
{
    /// <summary>Назва підпапки для файлів, розширення яких нам незнайоме.</summary>
    public const string OtherFolderName = "Other";

    /// <summary>Усі категорії у тому порядку, у якому вони виводяться у звіті.</summary>
    public static readonly FileCategory[] All =
    {
        new("Images", "зображення та графіка",
            new[] { "jpg", "jpeg", "png", "gif", "bmp", "webp", "svg", "tif", "tiff", "heic", "ico" }),

        new("Documents", "документи, тексти, таблиці та презентації",
            new[] { "pdf", "doc", "docx", "odt", "rtf", "txt", "md", "xls", "xlsx", "ods", "csv", "ppt", "pptx", "odp" }),

        new("Music", "аудіо",
            new[] { "mp3", "wav", "flac", "aac", "ogg", "oga", "m4a", "wma", "opus", "mid", "midi" }),

        new("Videos", "відео",
            new[] { "mp4", "avi", "mkv", "mov", "wmv", "webm", "flv", "m4v", "mpeg", "mpg" }),

        new("Archives", "архіви та стиснуті файли",
            new[] { "zip", "rar", "7z", "tar", "gz", "bz2", "xz", "iso" }),

        new("Installers", "інсталятори та пакети програм",
            new[] { "exe", "msi", "appx", "dmg", "pkg", "deb", "rpm", "apk", "appimage", "snap" }),

        new("Code", "файли з кодом і розмітка",
            new[] { "cs", "py", "java", "js", "ts", "tsx", "jsx", "c", "cpp", "h", "hpp", "go", "rs", "php", "rb", "kt", "sql", "html", "htm", "css", "scss", "json", "xml", "yml", "yaml", "sln", "csproj" }),

        new(OtherFolderName, "усе інше (розширення невідоме або його немає)",
            Array.Empty<string>()),
    };

    /// <summary>
    /// Зворотний словник «розширення → назва підпапки». Заповнюється один раз
    /// у статичному конструкторі, далі використовується лише для читання.
    /// </summary>
    private static readonly Dictionary<string, string> ExtensionToFolder = BuildLookup();

    private static Dictionary<string, string> BuildLookup()
    {
        // Порівняння без урахування регістру: "JPG", "jpg" і "Jpg" — те саме розширення.
        // Це той випадок, коли налаштування компаратора важливіше за будь-яку оптимізацію:
        // без нього файл "Фото.JPG" поїхав би в "Other".
        Dictionary<string, string> lookup = new(StringComparer.OrdinalIgnoreCase);

        foreach (FileCategory category in All)
        {
            foreach (string extension in category.Extensions)
            {
                // Категорію "Other" у словник не додаємо — вона використовується як запасний варіант.
                lookup[extension] = category.FolderName;
            }
        }

        return lookup;
    }

    /// <summary>
    /// Визначає назву підпапки для файлу за його розширенням.
    /// </summary>
    /// <param name="fileName">Повне ім'я файлу або лише його назва.</param>
    /// <returns>Назва підпапки ("Images", "Documents", ... або "Other").</returns>
    public static string FolderForFileName(string fileName)
    {
        // Path.GetExtension повертає розширення РАЗОМ із крапкою (".jpg"), а якщо розширення
        // немає — порожній рядок. Саме тому у словнику ключі без крапки.
        string extension = Path.GetExtension(fileName);

        if (extension.Length == 0)
        {
            // Наприклад, "README" або "file_without_extension" — розширення немає взагалі.
            return OtherFolderName;
        }

        // Тут важлива деталь: відрізаємо провідну крапку перед пошуком у словнику.
        string key = extension[1..]; // те саме, що extension.Substring(1)

        return ExtensionToFolder.TryGetValue(key, out string? folder) ? folder : OtherFolderName;
    }

    /// <summary>Повертає людський опис категорії за назвою підпапки.</summary>
    public static string Describe(string folderName)
    {
        foreach (FileCategory category in All)
        {
            if (category.FolderName == folderName)
            {
                return category.Description;
            }
        }

        // Захист на випадок, якщо колись у словник додадуть нову категорію й забудуть описати.
        return "без опису";
    }
}
