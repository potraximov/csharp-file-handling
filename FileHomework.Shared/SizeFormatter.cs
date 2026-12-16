namespace FileHomework.Shared;

/// <summary>
/// Перетворює «сирі» байти у зрозумілий людині рядок: 1.5 KB, 2.3 MB тощо.
///
/// Цей клас лежить в окремому проєкті <c>FileHomework.Shared</c> (бібліотека класів),
/// бо його використовують обидві програми: і сортувальник, і аналізатор тексту.
/// Замість того щоб копіювати код у два проєкти, ми робимо бібліотеку та додаємо
/// на неї посилання (Project Reference) — саме для цього придумані рішення (solutions)
/// з кількома проєктами.
/// </summary>
public static class SizeFormatter
{
    // У файлових менеджерах (і у Windows) прийнято вважати 1 KB = 1024 байти.
    // Строго кажучи, це KiB (кібібайт), але так роблять усі — тому робимо так само.
    private const double BytesInKilobyte = 1024d;
    private const double BytesInMegabyte = BytesInKilobyte * 1024;
    private const double BytesInGigabyte = BytesInMegabyte * 1024;

    /// <summary>Форматує розмір у байтах у рядок вигляду "12.4 KB".</summary>
    public static string Format(long bytes)
    {
        // Від'ємний розмір буває лише як ознака помилки читання метаданих.
        if (bytes < 0)
        {
            return "невідомо";
        }

        if (bytes < BytesInKilobyte)
        {
            return $"{bytes} B";
        }

        if (bytes < BytesInMegabyte)
        {
            return $"{bytes / BytesInKilobyte:F1} KB";
        }

        if (bytes < BytesInGigabyte)
        {
            return $"{bytes / BytesInMegabyte:F1} MB";
        }

        return $"{bytes / BytesInGigabyte:F2} GB";
    }
}
