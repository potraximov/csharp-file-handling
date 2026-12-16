using System.Diagnostics;
using System.Text.RegularExpressions;

namespace TextAnalyzer;

/// <summary>
/// Обчислює статистику тексту: рядки, слова, речення, символи та 10 найчастіших слів.
///
/// ── Про регулярні вирази ─────────────────────────────────────────────────────
/// Поділ тексту на слова — задача з підводними каміннями:
///   • у слові можуть бути апострофи: «п'ять», «м'яч», «комп'ютер»;
///   • можуть бути дефіси: «будь-який», «Слава-Україні»;
///   • є цифри: «2026», «18».
/// Тому замість наївного Split(' ') використовуємо шаблон:
///   [\p{L}\p{N}]+            — «літери та цифри» (\p{L} включає українські літери);
///   (?:['’\-][\p{L}\p{N}]+)* — необов'язкові частини через апостроф або дефіс.
///
/// Речення вважаємо «приблизно»: розділювачі — . ! ? … (для навчального прикладу цього достатньо;
/// реальні скорочення типу «і т. д.» потребують складнішого розбору).
/// </summary>
public static class TextStatisticsCalculator
{
    /// <summary>Слово: послідовність літер/цифр, можливо з апострофами та дефісами всередині.</summary>
    private static readonly Regex WordPattern = new(@"[\p{L}\p{N}]+(?:['’\-][\p{L}\p{N}]+)*", RegexOptions.Compiled);

    /// <summary>Речення: група символів, що закінчується . ! ? або …, плюс «хвіст» без такого знака.</summary>
    private static readonly Regex SentencePattern = new(@"[^.!?…]+[.!?…]+|[^.!?…]+$", RegexOptions.Compiled);

    /// <summary>Абзац: блоки тексту, розділені порожнім рядком.</summary>
    private static readonly Regex ParagraphPattern = new(@"\n[ \t]*\n", RegexOptions.Compiled);

    /// <summary>
    /// Службові слова (прийменники, сполучники, займенники, частки), які не несуть смислу.
    /// Використовуються лише для «бонусного» списку — основний топ-10 рахується по всіх словах.
    /// </summary>
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "і", "й", "та", "а", "але", "чи", "або", "в", "у", "не", "що", "як", "на", "з", "із", "зі",
        "до", "за", "по", "від", "для", "про", "без", "через", "після", "перед", "між", "при",
        "це", "цей", "ця", "ці", "той", "та", "те", "він", "вона", "воно", "вони", "ми", "ви",
        "я", "ти", "свій", "своя", "своє", "свої", "ще", "вже", "тільки", "дуже", "можна", "треба",
        "був", "була", "було", "були", "є", "то", "так", "ні", "же", "б", "би", "його", "її", "їх",
        "коли", "де", "хто", "щоб", "the", "a", "an", "of", "and", "to", "in", "is",
    };

    /// <summary>
    /// Обчислює всю статистику по вже прочитаному вмісту файлу.
    /// </summary>
    public static TextStatistics Calculate(TextFileContent content)
    {
        // Stopwatch вимірює реальний час роботи — цікаво і корисно для звіту.
        Stopwatch stopwatch = Stopwatch.StartNew();

        TextStatistics stats = new()
        {
            FilePath = content.FullPath,
            SizeBytes = content.SizeBytes,
            EncodingName = content.EncodingName,
            AnalyzedAt = DateTime.Now,
        };

        // ── Крок 1. Рядки ─────────────────────────────────────────────────────────
        // Масив lines у нас уже є: StreamReader поділив текст по \n та \r\n.
        stats.TotalLines = content.Lines.Length;

        foreach (string line in content.Lines)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                stats.NonEmptyLines++;
            }
        }

        // ── Крок 2. Складаємо текст назад в один рядок для «векторного» аналізу ────
        // Для регулярних виразів зручніше мати суцільний текст, тому з'єднуємо рядки
        // символом переносу. Саме тому розмір у символах буде трохи більшим,
        // ніж сума довжин рядків (додаються переноси).
        string text = string.Join("\n", content.Lines);

        stats.CharactersWithSpaces = text.Length;

        foreach (char symbol in text)
        {
            if (!char.IsWhiteSpace(symbol))
            {
                stats.CharactersWithoutSpaces++;
            }

            if (char.IsLetter(symbol))
            {
                stats.LettersCount++;
            }

            if (char.IsDigit(symbol))
            {
                stats.DigitsCount++;
            }
        }

        // ── Крок 3. Абзаци ────────────────────────────────────────────────────────
        // Абзац — це блок тексту, відокремлений порожнім рядком.
        // Тому ділимо текст по «двох переносах», а потім відкидаємо порожні шматки.
        int paragraphs = 0;

        foreach (string block in ParagraphPattern.Split(text))
        {
            if (!string.IsNullOrWhiteSpace(block))
            {
                paragraphs++;
            }
        }

        stats.Paragraphs = paragraphs;

        // ── Крок 4. Слова ─────────────────────────────────────────────────────────
        // Matches повертає всі збіги. Кожен збіг — це одне слово.
        MatchCollection words = WordPattern.Matches(text);
        stats.WordsCount = words.Count;

        // Словник «слово → скільки разів». Компаратор OrdinalIgnoreCase робить так,
        // щоб «Файл», «файл» і «ФАЙЛ» вважалися одним словом.
        Dictionary<string, int> frequency = new(StringComparer.OrdinalIgnoreCase);

        long totalWordLength = 0;
        string longestWord = string.Empty;

        foreach (Match match in words)
        {
            string word = match.Value;

            // TryGetValue + інкремент: класичний спосіб підрахунку без подвійного пошуку в словнику.
            frequency[word] = frequency.TryGetValue(word, out int count) ? count + 1 : 1;

            totalWordLength += word.Length;

            // Найдовше слово. Суворо «>» означає, що при однаковій довжині
            // залишиться те, яке зустрілося раніше.
            if (word.Length > longestWord.Length)
            {
                longestWord = word;
            }
        }

        stats.LongestWord = longestWord;
        stats.UniqueWordsCount = frequency.Count;

        // Захист від ділення на нуль: у порожньому файлі слів немає.
        stats.AverageWordLength = stats.WordsCount == 0 ? 0 : (double)totalWordLength / stats.WordsCount;

        // ── Крок 5. Речення ───────────────────────────────────────────────────────
        int sentences = 0;

        foreach (Match match in SentencePattern.Matches(text))
        {
            // Реченням вважаємо лише той шматок, у якому є хоч одне слово.
            // Інакше порожні рядки між абзацами теж «виглядали б» як речення.
            if (WordPattern.IsMatch(match.Value))
            {
                sentences++;
            }
        }

        stats.SentencesCount = sentences;
        stats.AverageWordsPerSentence = sentences == 0 ? 0 : (double)stats.WordsCount / sentences;

        // Оцінка часу читання: доросла людина читає «про себе» приблизно 200 слів за хвилину.
        double minutes = stats.WordsCount / 200d;
        stats.ReadingTime = TimeSpan.FromMinutes(minutes);

        // ── Крок 6. 10 найчастіших слів ───────────────────────────────────────────
        // Сортуємо: спочатку за частотою (більше — вище), при однаковій частоті —
        // за алфавітом, щоб порядок був стабільним і звіт не «стрибав» між запусками.
        List<KeyValuePair<string, int>> ordered = frequency
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (KeyValuePair<string, int> pair in ordered.Take(10))
        {
            stats.TopWords.Add(new WordFrequency(
                pair.Key,
                pair.Value,
                stats.WordsCount == 0 ? 0 : pair.Value * 100d / stats.WordsCount));
        }

        // Бонус: те саме, але без службових слів — видно, про що текст насправді.
        // Додатково відкидаємо «слова» з самих лише цифр («20», «18»): у списку
        // ЗМІСТОВНИХ слів числа лише заважають читати картину тексту.
        foreach (KeyValuePair<string, int> pair in ordered
                     .Where(pair => !StopWords.Contains(pair.Key) && !IsNumberOnly(pair.Key))
                     .Take(10))
        {
            stats.TopMeaningfulWords.Add(new WordFrequency(
                pair.Key,
                pair.Value,
                stats.WordsCount == 0 ? 0 : pair.Value * 100d / stats.WordsCount));
        }

        stopwatch.Stop();
        stats.Elapsed = stopwatch.Elapsed;

        return stats;
    }

    /// <summary>
    /// Перевіряє, чи складається «слово» лише з цифр (наприклад, «2026» або «18»).
    ///
    /// Навіщо: регулярний вираз вважає числа словами — для загальної статистики це
    /// нормально, але в списку ЗМІСТОВНИХ слів числа тільки заважають.
    /// <see cref="string.All{T}"/> (LINQ) повертає <c>true</c> лише якщо умова
    /// виконується для КОЖНОГО символу; порожній рядок дав би <c>true</c>,
    /// тому його відсіюємо окремо. Літери з діакритикою (наприклад «ї») цифрами не є,
    /// тож <see cref="char.IsDigit"/> їх не пропустить.
    /// </summary>
    private static bool IsNumberOnly(string word)
    {
        return word.Length > 0 && word.All(char.IsDigit);
    }
}
