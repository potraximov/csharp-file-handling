namespace TextAnalyzer;

/// <summary>
/// Результат читання текстового файлу.
/// </summary>
/// <param name="FullPath">Повний шлях до файлу.</param>
/// <param name="Lines">Усі рядки файлу (без символів переносу рядка в кінці кожного).</param>
/// <param name="SizeBytes">Розмір файлу в байтах — беремо з FileInfo, а не з кількості символів.</param>
/// <param name="EncodingName">Кодування, яке визначив StreamReader (наприклад, "utf-8").</param>
public sealed record TextFileContent(string FullPath, string[] Lines, long SizeBytes, string EncodingName);

/// <summary>
/// Частота одного слова у тексті.
/// </summary>
/// <param name="Word">Саме слово (у тому вигляді, як воно вперше зустрілося).</param>
/// <param name="Count">Скільки разів слово зустрічається.</param>
/// <param name="Percent">Яку частку від усіх слів складає це слово, у відсотках.</param>
public sealed record WordFrequency(string Word, int Count, double Percent);

/// <summary>
/// Повний набір статистики по тексту. Це «модель результату»: обчисленням займається
/// <see cref="TextStatisticsCalculator"/>, записом у файл — <see cref="StatsReportWriter"/>.
/// </summary>
public sealed class TextStatistics
{
    // ── Дані про файл ─────────────────────────────────────────────────────────
    /// <summary>Шлях до проаналізованого файлу.</summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary>Розмір файлу в байтах.</summary>
    public long SizeBytes { get; set; }

    /// <summary>Кодування, визначене при читанні.</summary>
    public string EncodingName { get; set; } = string.Empty;

    /// <summary>Коли зроблено аналіз.</summary>
    public DateTime AnalyzedAt { get; set; }

    /// <summary>Скільки часу зайняв аналіз.</summary>
    public TimeSpan Elapsed { get; set; }

    // ── Рядки й абзаци ────────────────────────────────────────────────────────
    /// <summary>Загальна кількість рядків (включно з порожніми).</summary>
    public int TotalLines { get; set; }

    /// <summary>Кількість непорожніх рядків.</summary>
    public int NonEmptyLines { get; set; }

    /// <summary>Кількість абзаців (блоки тексту, розділені порожніми рядками).</summary>
    public int Paragraphs { get; set; }

    // ── Символи ───────────────────────────────────────────────────────────────
    /// <summary>Усього символів, включно з пробілами та переносами рядків.</summary>
    public int CharactersWithSpaces { get; set; }

    /// <summary>Символів без пробілів і службових символів.</summary>
    public int CharactersWithoutSpaces { get; set; }

    /// <summary>Кількість літер (українських та будь-яких інших).</summary>
    public int LettersCount { get; set; }

    /// <summary>Кількість цифр.</summary>
    public int DigitsCount { get; set; }

    // ── Слова й речення ───────────────────────────────────────────────────────
    /// <summary>Загальна кількість слів.</summary>
    public int WordsCount { get; set; }

    /// <summary>Кількість унікальних слів (без урахування регістру).</summary>
    public int UniqueWordsCount { get; set; }

    /// <summary>Кількість речень.</summary>
    public int SentencesCount { get; set; }

    /// <summary>Середня довжина слова в символах.</summary>
    public double AverageWordLength { get; set; }

    /// <summary>Середня кількість слів у реченні.</summary>
    public double AverageWordsPerSentence { get; set; }

    /// <summary>Найдовше слово тексту.</summary>
    public string LongestWord { get; set; } = string.Empty;

    /// <summary>Оцінка часу читання «про себе» (приблизно 200 слів за хвилину).</summary>
    public TimeSpan ReadingTime { get; set; }

    // ── Найчастіші слова ──────────────────────────────────────────────────────
    /// <summary>10 найчастіших слів тексту (як вимагає завдання).</summary>
    public List<WordFrequency> TopWords { get; } = new();

    /// <summary>Бонус: 10 найчастіших слів без службових (прийменників, сполучників, займенників).</summary>
    public List<WordFrequency> TopMeaningfulWords { get; } = new();
}
