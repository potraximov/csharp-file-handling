using System.Text;

namespace TextAnalyzer;

/// <summary>
/// Читання текстового файлу через <see cref="StreamReader"/>.
///
/// Чому саме StreamReader, а не File.ReadAllText?
///   • читання йде ПОТОКОВО — рядок за рядком, не завантажуючи весь файл у пам'ять одразу;
///     для файлу на 500 МБ це принципово;
///   • StreamReader сам визначає кодування за BOM (міткою на початку файлу);
///   • рядки вже поділені — не треба самостійно шукати \n і \r\n;
///   • можна зупинитися, коли потрібно (наприклад, прочитати лише перші 100 рядків).
///
/// Ми все ж зберігаємо рядки в масив, бо для статистики текст потрібен цілком,
/// але робимо це свідомо, а не «випадково».
/// </summary>
public static class TextFileReader
{
    /// <summary>
    /// Читає файл і повертає його вміст разом із технічною інформацією.
    /// </summary>
    /// <param name="path">Шлях до текстового файлу.</param>
    /// <exception cref="ArgumentException">Шлях порожній.</exception>
    /// <exception cref="FileNotFoundException">Файлу не існує.</exception>
    /// <exception cref="DirectoryNotFoundException">Папки з файлом не існує.</exception>
    /// <exception cref="UnauthorizedAccessException">Файл позначено «лише для читання» або немає прав.</exception>
    /// <exception cref="IOException">Інші проблеми вводу/виводу (файл зайнятий, мережева папка недоступна тощо).</exception>
    public static TextFileContent Read(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Шлях до файлу не може бути порожнім.", nameof(path));
        }

        // File.Exists — дешева перевірка, яка дозволяє дати зрозуміле повідомлення замість
        // винятку з глибини системи. Але остаточна перевірка все одно відбувається
        // при відкритті: між нашими рядками файл міг зникнути (це називають «станом гонки»).
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Файлу не існує: {path}", path);
        }

        string fullPath = Path.GetFullPath(path);

        // FileInfo дає метадані файлу без його читання: розмір, дату зміни, атрибути.
        FileInfo fileInfo = new(fullPath);

        List<string> lines = new();

        // using гарантує, що дескриптор файлу буде звільнено навіть при помилці.
        // Параметри: шлях; кодування за замовчуванням; detectEncodingFromByteOrderMarks —
        // якщо на початку файлу є BOM, StreamReader змінить кодування автоматично;
        // bufferSize — розмір внутрішнього буфера читання.
        using (StreamReader reader = new(fullPath, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 4096))
        {
            string? line;

            // Класичний цикл читання: ReadLine() повертає null, коли рядки закінчилися.
            // Це найпоширеніша ідіома роботи зі StreamReader.
            //
            // Альтернатива — перевіряти reader.EndOfStream, але тоді потрібно
            // стежити за порядком: спочатку перевірка, потім читання. Цикл із null простіший.
            while ((line = reader.ReadLine()) is not null)
            {
                lines.Add(line);
            }

            // reader.CurrentEncoding показує, яке кодування реально використалося
            // (може відрізнятися від заданого, якщо у файлі був BOM іншого кодування).
            return new TextFileContent(fullPath, lines.ToArray(), fileInfo.Length, reader.CurrentEncoding.WebName);
        }
    }
}
