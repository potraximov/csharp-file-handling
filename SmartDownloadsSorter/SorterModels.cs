namespace SmartDownloadsSorter;

/// <summary>
/// Запис про один успішно переміщений файл.
/// </summary>
/// <param name="FileName">Ім'я файлу ДО переміщення (наприклад, "photo.jpg").</param>
/// <param name="CategoryFolder">Назва підпапки, у яку поїхав файл (наприклад, "Images").</param>
/// <param name="NewFileName">Ім'я файлу ПІСЛЯ переміщення — може відрізнятися, якщо був конфлікт імен.</param>
/// <param name="SizeBytes">Розмір файлу в байтах.</param>
public sealed record MoveRecord(string FileName, string CategoryFolder, string NewFileName, long SizeBytes)
{
    /// <summary>
    /// Чи було ім'я змінене, щоб не перезаписати вже наявний файл.
    /// Порівнюємо рядки так, як це робить файлова система: регістр зазвичай не має значення.
    /// </summary>
    public bool Renamed => !string.Equals(FileName, NewFileName, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Підсумок по одній категорії: скільки файлів і який їхній сумарний обсяг.</summary>
public sealed record CategorySummary(string FolderName, int FilesCount, long TotalBytes);

/// <summary>Файл, який ми свідомо НЕ торкалися, і причина цього.</summary>
public sealed record SkippedRecord(string FileName, string Reason);

/// <summary>Файл, з яким виникла помилка (наприклад, немає прав на запис), і текст помилки.</summary>
public sealed record ErrorRecord(string FileName, string Message);

/// <summary>
/// Повний результат одного запуску сортувальника.
/// Клас-«звіт»: логіка сортування лише наповнює його, а окремий клас <see cref="ReportWriter"/>
/// відповідає за запис у файл. Такий поділ обов'язків спрощує і тестування, і супровід.
/// </summary>
public sealed class SortingReport
{
    /// <summary>Папка, яку сортували (повний шлях).</summary>
    public string SourceFolder { get; set; } = string.Empty;

    /// <summary>Коли почався запуск.</summary>
    public DateTime StartedAt { get; set; }

    /// <summary>Скільки часу тривала робота.</summary>
    public TimeSpan Elapsed { get; set; }

    /// <summary>true — це був «пробний» запуск без переміщення файлів (dry-run).</summary>
    public bool DryRun { get; set; }

    /// <summary>Скільки файлів узагалі знайшли у папці (до відсіювання прихованих).</summary>
    public int ScannedFiles { get; set; }

    /// <summary>Успішно переміщені файли.</summary>
    public List<MoveRecord> Moved { get; } = new();

    /// <summary>Файли, які ми навмисно пропустили.</summary>
    public List<SkippedRecord> Skipped { get; } = new();

    /// <summary>Файли, з якими виникли помилки.</summary>
    public List<ErrorRecord> Errors { get; } = new();

    /// <summary>Скільки файлів отримали нове ім'я через конфлікт.</summary>
    public int RenamedCount
    {
        get
        {
            int count = 0;

            foreach (MoveRecord record in Moved)
            {
                if (record.Renamed)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>Сумарний обсяг переміщених файлів у байтах.</summary>
    public long TotalBytesMoved
    {
        get
        {
            long total = 0;

            foreach (MoveRecord record in Moved)
            {
                total += record.SizeBytes;
            }

            return total;
        }
    }

    /// <summary>
    /// Підсумки по категоріях, відсортовані у «людському» порядку з <see cref="FileCategories.All"/>,
    /// а не за алфавітом. Порожні категорії у звіт не потрапляють.
    /// </summary>
    public List<CategorySummary> GetSummaries()
    {
        List<CategorySummary> result = new();

        foreach (FileCategory category in FileCategories.All)
        {
            int count = 0;
            long bytes = 0;

            foreach (MoveRecord record in Moved)
            {
                if (record.CategoryFolder == category.FolderName)
                {
                    count++;
                    bytes += record.SizeBytes;
                }
            }

            if (count > 0)
            {
                result.Add(new CategorySummary(category.FolderName, count, bytes));
            }
        }

        return result;
    }

    /// <summary>Переміщені файли однієї категорії (для групового виводу у звіті).</summary>
    public List<MoveRecord> GetMovedInCategory(string folderName)
    {
        List<MoveRecord> result = new();

        foreach (MoveRecord record in Moved)
        {
            if (record.CategoryFolder == folderName)
            {
                result.Add(record);
            }
        }

        return result;
    }
}
