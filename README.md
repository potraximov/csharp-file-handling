# Робота з файлами в C# — сортувальник «Завантажень» і аналізатор тексту

Домашнє завдання з теми **«Робота з файлами»** для **JetBrains Rider** / **.NET 8**.
У рішенні дві самостійні програми та одна спільна бібліотека:

| Проєкт | Завдання |
|---|---|
| `SmartDownloadsSorter` | **№1.** «Розумний сортувальник папки Завантаження» — розкладає файли по підпапках за розширенням, вирішує конфлікти імен, пише звіт у файл |
| `TextAnalyzer` | **№2.** «Аналізатор тексту» — читає файл через `StreamReader`, рахує рядки, слова, речення й топ-10 слів, зберігає звіт у `<ім'я_файлу>_stats.txt` |
| `FileHomework.Shared` | Спільна бібліотека класів: `SizeFormatter` (байти → «12.4 KB»), яку використовують обидві програми |

Обидві програми мають **демо-режим**: запуск без аргументів сам створює безпечну
демонстраційну папку в `demo/` і показує роботу від початку до кінця. Ваші справжні
файли при цьому не використовуються.

---

## Швидкий старт

```bash
git clone https://github.com/potraximov/csharp-file-handling.git
cd csharp-file-handling

# Завдання 1 — демо-сортування (файли створюються програмою)
dotnet run --project SmartDownloadsSorter

# Завдання 2 — демо-аналіз тексту
dotnet run --project TextAnalyzer
```

### Робота зі справжніми файлами

```bash
# спочатку подивитися ПЛАН, нічого не переміщуючи
dotnet run --project SmartDownloadsSorter -- --dry-run ~/Downloads

# коли план влаштовує — виконати (програма спитає підтвердження)
dotnet run --project SmartDownloadsSorter -- ~/Downloads

# проаналізувати власний текстовий файл
dotnet run --project TextAnalyzer -- ~/Documents/notes.txt
```

Ключі сортувальника: `--dry-run` (`-n`) — план без змін, `--yes` (`-y`) — без запитання,
`--help` (`-h`) — довідка. В аналізатора є лише `--help`.

### У JetBrains Rider

1. `File → Open` → вибрати **`FileHandlingHomework.sln`** (не окремий `.cs`).
2. Дочекатися, поки Rider підтягне .NET SDK.
3. Угорі вибрати конфігурацію `SmartDownloadsSorter` або `TextAnalyzer` і натиснути ▶.
4. Щоб передати аргументи: `Run → Edit Configurations…` → поле **Program arguments**
   (наприклад `--dry-run ~/Downloads`).

> Для демо-режиму важливо, щоб **Working directory** був папкою рішення: саме там
> створюється `demo/`. У Rider це типова поведінка за замовчуванням.

---

## Завдання 1. «Розумний сортувальник папки Завантаження»

Що робить програма:

1. Читає список файлів у корені вказаної папки (`Directory.GetFiles`, без заходу в підпапки).
2. Визначає категорію за розширенням і переміщує файл у відповідну підпапку:

   | Підпапка | Розширення |
   |---|---|
   | `Images` | jpg, jpeg, png, gif, bmp, webp, svg, tiff, heic, ico |
   | `Documents` | pdf, doc(x), odt, rtf, txt, md, xls(x), ods, csv, ppt(x), odp |
   | `Music` | mp3, wav, flac, aac, ogg, m4a, wma, opus, midi |
   | `Videos` | mp4, avi, mkv, mov, wmv, webm, flv, m4v, mpeg |
   | `Archives` | zip, rar, 7z, tar, gz, bz2, xz, iso |
   | `Installers` | exe, msi, appx, dmg, pkg, deb, rpm, apk, appimage, snap |
   | `Code` | cs, py, java, js, ts, c, cpp, go, rs, php, rb, kt, sql, html, css, json, xml, yml, sln, csproj |
   | `Other` | усе інше, зокрема файли без розширення |

3. Якщо у підпапці **вже є файл із таким ім'ям**, до назви додається номер перед
   розширенням: `photo.jpg` → `photo (1).jpg` → `photo (2).jpg`. Наявний файл
   **ніколи не перезаписується**.
4. Зберігає докладний звіт у `_reports/sorting-report-<дата>_<час>.txt`:
   підсумок за категоріями, перелік переміщених і перейменованих файлів, пропущені файли, помилки.

Додаткові деталі, які варто помітити:

* **Приховані файли** (ім'я з крапки або атрибут `Hidden`) не чіпаються — вони лише потрапляють у звіт.
* **Вкладені папки користувача** не скануються: програма працює лише з коренем папки.
* **Один проблемний файл не зриває всю роботу**: кожен файл обробляється у власному `try/catch`,
  а помилка (`IOException`, `UnauthorizedAccessException`) потрапляє у звіт.
* **`--dry-run`** показує точний план (з урахуванням конфліктів імен) і нічого не переміщує.
* **Демо-папка** перестворюється з нуля при кожному запуску, тому результат повторюваний.
  Програма видаляє лише ту папку, у якій лежить її власний файл-маркер.

### Файли проєкту

| Файл | Роль |
|---|---|
| `Program.cs` | діалог з користувачем: розбір аргументів, підтвердження, підсумок у консоль |
| `DownloadFolderSorter.cs` | сама логіка: скан, вибір категорії, підбір вільного імені, `File.Move` |
| `FileCategories.cs` | довідник «розширення → підпапка» (словник з `OrdinalIgnoreCase`) |
| `SorterModels.cs` | моделі результату: `SortingReport`, `MoveRecord`, `SkippedRecord`, `ErrorRecord` |
| `ReportWriter.cs` | запис звіту через `StreamWriter` |
| `DemoDownloadsBuilder.cs` | створення демо-папки зі «складними випадками» |
| `../FileHomework.Shared/SizeFormatter.cs` | форматування розмірів файлів |

---

## Завдання 2. «Аналізатор тексту»

Що робить програма:

1. Читає файл **через `StreamReader`** — рядок за рядком (`ReadLine()` до `null`),
   з автоматичним визначенням кодування за BOM.
2. Рахує статистику:
   * **рядки** (усього й непорожні) та **абзаци**;
   * **слова** (усього й унікальні, без урахування регістру);
   * **речення** (фрагменти, що закінчуються `.`, `!`, `?` або `…`);
   * символи з пробілами й без, літери, цифри;
   * середню довжину слова, середню кількість слів у реченні, найдовше слово;
   * **10 найчастіших слів** із частотою та відсотком;
   * бонус: топ-10 **змістових** слів — без прийменників, сполучників і займенників.
3. Зберігає результат у **`<ім'я_файлу>_stats.txt`** поруч із проаналізованим файлом:
   `notes.txt` → `notes_stats.txt`.

Як рахуються слова — головна тонкість завдання. Наївний `Split(' ')` зламався б на
апострофах і дефісах, тому використовується регулярний вираз:

```csharp
// «літери/цифри», можливо з апострофами та дефісами всередині
private static readonly Regex WordPattern = new(@"[\p{L}\p{N}]+(?:['’\-][\p{L}\p{N}]+)*");
```

* `\p{L}` включає українські літери, тому «п'ять», «будь-який» і «комп'ютер» — по одному слову.
* Регістр не враховується: «Файл» і «файл» — одне й те саме слово.
* Різні форми слова («файл» / «файлів») вважаються різними — для їх об'єднання потрібна
  лематизація, це вже поза межами завдання (про це чесно написано в самому звіті).

### Файли проєкту

| Файл | Роль |
|---|---|
| `Program.cs` | аргументи, демо-режим, вивід статистики в консоль |
| `TextFileReader.cs` | читання файлу через `StreamReader` + метадані з `FileInfo` |
| `TextStatisticsCalculator.cs` | усі обчислення: регулярні вирази, словник частот, топ-10 |
| `TextStatistics.cs` | моделі: `TextFileContent`, `WordFrequency`, `TextStatistics` |
| `StatsReportWriter.cs` | запис звіту `<ім'я>_stats.txt` через `StreamWriter` |
| `WordForms.cs` | правильні форми слова «раз»: 1 раз, 2 рази, 5 разів |
| `SampleTextBuilder.cs` | демо-текст з абзацами, апострофами, цифрами й повторюваними словами |

---

## Шпаргалка: робота з файлами в C#

```csharp
// ── Шляхи ────────────────────────────────────────────────────────────────
Path.Combine(folder, "Images")        // склеїти шлях (працює і на Windows, і на Linux)
Path.GetFileName(path)                // "photo.jpg"
Path.GetFileNameWithoutExtension(path) // "photo"
Path.GetExtension(path)               // ".jpg"  (разом із крапкою!)
Path.GetDirectoryName(path)           // папка файлу
Path.GetFullPath(relative)            // відносний шлях → абсолютний

// ── Папки ────────────────────────────────────────────────────────────────
Directory.Exists(folder);
Directory.GetFiles(folder, "*", SearchOption.TopDirectoryOnly); // лише корінь
Directory.GetFiles(folder, "*", SearchOption.AllDirectories);   // з підпапками
Directory.CreateDirectory(folder);    // не падає, якщо папка вже є
Directory.Delete(folder, recursive: true);

// ── Файли ────────────────────────────────────────────────────────────────
File.Exists(path);
new FileInfo(path).Length;            // розмір у байтах
File.GetAttributes(path);             // FileAttributes.Hidden тощо
File.Move(source, destination);       // НЕ перезаписує наявний файл → IOException
File.Delete(path);

// ── Читання ──────────────────────────────────────────────────────────────
using StreamReader reader = new(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
string? line;
while ((line = reader.ReadLine()) is not null) { /* ... */ }
reader.CurrentEncoding.WebName;       // кодування, яке реально використалося

// ── Запис ────────────────────────────────────────────────────────────────
using StreamWriter writer = new(path, append: false, Encoding.UTF8);
writer.WriteLine("рядок");
```

**Що варто пам'ятати:**

* `using` біля `StreamReader`/`StreamWriter` обов'язковий — інакше файл залишиться відкритим.
* `File.Move` не перезаписує ціль: саме тому програма заздалегідь підбирає вільне ім'я.
* Перебирати файли й **одночасно** їх переміщувати небезпечно — спочатку `GetFiles` у масив,
  потім цикл.
* `Encoding.UTF8` при записі додає BOM; щоб без нього — `new UTF8Encoding(false)`.
* `Directory.GetFiles` не повертає приховані файли у Windows-стилі лише частково — надійніше
  перевіряти `File.GetAttributes` і крапку на початку імені.
* Винятки файлової системи варто ловити **окремо**: `FileNotFoundException`,
  `DirectoryNotFoundException`, `UnauthorizedAccessException`, `IOException`.

---

## Структура рішення

```
csharp-file-handling/
├── FileHandlingHomework.sln        # відкривати це у Rider
├── README.md
├── SmartDownloadsSorter/
│   ├── SmartDownloadsSorter.csproj
│   ├── Program.cs
│   ├── DownloadFolderSorter.cs
│   ├── FileCategories.cs
│   ├── SorterModels.cs
│   ├── ReportWriter.cs
│   └── DemoDownloadsBuilder.cs
├── TextAnalyzer/
│   ├── TextAnalyzer.csproj
│   ├── Program.cs
│   ├── TextFileReader.cs
│   ├── TextStatistics.cs
│   ├── TextStatisticsCalculator.cs
│   ├── StatsReportWriter.cs
│   ├── WordForms.cs
│   └── SampleTextBuilder.cs
├── FileHomework.Shared/            # бібліотека класів, спільна для обох програм
│   ├── FileHomework.Shared.csproj
│   └── SizeFormatter.cs
└── demo/                           # створюється програмами під час запуску (у git не зберігається)
    ├── Downloads/                  # пісочниця сортувальника
    └── sample-text/                # текст-зразок і його звіт
```

`demo/` додано до `.gitignore`: це результат роботи програм, а не вихідний код.

---

## Вимоги

* .NET SDK **8.0** або новіший (`dotnet --version`)
* JetBrains Rider 2024.1+ (або просто `dotnet run`)

## Ідеї для власних вправ

1. Додати в сортувальник категорії за датою («сьогодні», «цього місяця», «архів») —
   знадобиться `File.GetCreationTime` / `File.GetLastWriteTime`.
2. Зробити «відкат»: перед переміщенням зберігати журнал «звідки → куди» і вміти
   повертати файли назад за цим журналом.
3. Навчити аналізатор об'єднувати форми слів (лематизація) і порівняти топ-10 «до» та «після».
4. Читати файл не повністю, а потоково, рахуючи статистику «на льоту» — тоді програма
   подужає файл, більший за оперативну пам'ять.
5. Додати до аналізатора звіт у форматі CSV, який легко відкрити в Excel.

**Гарного настрою та легкого коду!** 🚀