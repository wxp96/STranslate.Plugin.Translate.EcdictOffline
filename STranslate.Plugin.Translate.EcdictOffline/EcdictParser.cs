using System.Collections.ObjectModel;
using System.Text.RegularExpressions;

namespace STranslate.Plugin.Translate.EcdictOffline;

internal static partial class EcdictParser
{
    private static readonly Dictionary<string, string> ExamTagMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["zk"] = "中考",
        ["gk"] = "高考",
        ["cet4"] = "CET4",
        ["cet6"] = "CET6",
        ["ky"] = "考研",
        ["toefl"] = "TOEFL",
        ["ielts"] = "IELTS",
        ["gre"] = "GRE"
    };

    [GeneratedRegex(@"^(?<pos>[a-zA-Z]{1,6}\.)\s*(?<mean>.+)$")]
    private static partial Regex PosLineRegex();

    public static void PopulateResult(
        EcdictEntry entry,
        EcdictEntry? lemmaEntry,
        Settings settings,
        DictionaryResult result)
    {
        result.Text = entry.Word;
        result.ResultType = DictionaryResultType.Success;

        // 1. 音标（OutputControl.xaml 会自动包裹 /.../，此处去除首尾斜杠与括号）
        var phonetic = CleanPhonetic(entry.Phonetic);
        if (string.IsNullOrWhiteSpace(phonetic) && lemmaEntry != null)
            phonetic = CleanPhonetic(lemmaEntry.Phonetic);

        if (!string.IsNullOrWhiteSpace(phonetic))
        {
            result.Symbols.Add(new Symbol
            {
                Label = "IPA",
                Phonetic = phonetic,
                AudioUrl = string.Empty
            });
        }

        // 2. 中文释义（按词性分组）
        ParseDefinitions(entry.Translation, fallbackPos: "释义", result.DictMeans);

        // 3. 可选英文释义
        if (settings.ShowEnglishDefinition && !string.IsNullOrWhiteSpace(entry.Definition))
        {
            ParseDefinitions(entry.Definition, fallbackPos: "EN", result.DictMeans);
        }

        // 4. 词形变化
        ParseExchange(entry.Exchange, result);

        // 5. 考试标签 / 柯林斯 / 牛津3000
        if (settings.ShowExamTags)
        {
            ParseTags(entry, result.Tags);
        }
    }

    public static string? ExtractLemma(string exchange)
    {
        if (string.IsNullOrWhiteSpace(exchange))
            return null;

        foreach (var part in exchange.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = part.IndexOf(':');
            if (idx <= 0 || idx >= part.Length - 1)
                continue;

            if (part[..idx] == "0")
            {
                var lemma = part[(idx + 1)..].Trim();
                if (!string.IsNullOrWhiteSpace(lemma))
                    return lemma;
            }
        }

        return null;
    }

    private static string CleanPhonetic(string raw)
    {
        return raw.Trim().Trim('/', '[', ']').Trim();
    }

    private static void ParseDefinitions(string rawText, string fallbackPos, ObservableCollection<DictMean> target)
    {
        if (string.IsNullOrWhiteSpace(rawText))
            return;

        var normalized = rawText.Replace("\\n", "\n").Replace("\r\n", "\n");
        var lines = normalized.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var line in lines)
        {
            var match = PosLineRegex().Match(line);
            if (match.Success)
            {
                var pos = match.Groups["pos"].Value.Trim();
                var meanText = match.Groups["mean"].Value.Trim();
                if (string.IsNullOrWhiteSpace(meanText))
                    continue;

                var existing = target.FirstOrDefault(m => m.PartOfSpeech.Equals(pos, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    existing.Means.Add(meanText);
                }
                else
                {
                    target.Add(new DictMean
                    {
                        PartOfSpeech = pos,
                        Means = [meanText]
                    });
                }
            }
            else
            {
                var existing = target.FirstOrDefault(m => m.PartOfSpeech.Equals(fallbackPos, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    existing.Means.Add(line);
                }
                else
                {
                    target.Add(new DictMean
                    {
                        PartOfSpeech = fallbackPos,
                        Means = [line]
                    });
                }
            }
        }
    }

    private static void ParseExchange(string exchange, DictionaryResult result)
    {
        if (string.IsNullOrWhiteSpace(exchange))
            return;

        foreach (var part in exchange.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = part.IndexOf(':');
            if (idx <= 0 || idx >= part.Length - 1)
                continue;

            var code = part[..idx].Trim();
            var value = part[(idx + 1)..].Trim();
            if (string.IsNullOrWhiteSpace(value))
                continue;

            switch (code)
            {
                case "s":
                    AddUnique(result.Plurals, value);
                    break;
                case "p":
                    AddUnique(result.PastTense, value);
                    break;
                case "d":
                    AddUnique(result.PastParticiple, value);
                    break;
                case "i":
                    AddUnique(result.PresentParticiple, value);
                    break;
                case "3":
                    AddUnique(result.ThirdPersonSingular, value);
                    break;
                case "r":
                    AddUnique(result.Comparative, value);
                    break;
                case "t":
                    AddUnique(result.Superlative, value);
                    break;
            }
        }
    }

    private static void ParseTags(EcdictEntry entry, ObservableCollection<string> tags)
    {
        if (!string.IsNullOrWhiteSpace(entry.Tag))
        {
            foreach (var rawTag in entry.Tag.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var mapped = ExamTagMap.TryGetValue(rawTag, out var label) ? label : rawTag.ToUpperInvariant();
                AddUnique(tags, mapped);
            }
        }

        if (entry.Oxford == 1)
            AddUnique(tags, "牛津3000");

        if (entry.Collins > 0)
            AddUnique(tags, $"柯林斯{entry.Collins}★");
    }

    private static void AddUnique(ObservableCollection<string> collection, string value)
    {
        if (!collection.Contains(value))
            collection.Add(value);
    }
}
