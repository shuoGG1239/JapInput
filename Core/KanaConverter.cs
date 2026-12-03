using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace JapInput.Core;

/// <summary>假名书写体系.</summary>
public enum KanaType
{
    /// <summary>平假名 (か).</summary>
    Hiragana,

    /// <summary>片假名 (カ).</summary>
    Katakana,
}

/// <summary>
/// 罗马音 ⇄ 假名转换. 规则与原 PyQt 版本完全一致:
/// jp.data 中是 "假名 = 罗马音", hira_kake.data 中是 "平假名 片假名".
/// </summary>
public static class KanaConverter
{
    private static readonly Dictionary<string, string> RomajiToKana = new(StringComparer.Ordinal);
    private static readonly Dictionary<char, char> HiraganaToKatakana = new();
    private static readonly Dictionary<char, char> KatakanaToHiragana = new();
    private static readonly Regex EntryPattern = new(@"([^\s]+)\s+=\s+(\w+)", RegexOptions.Compiled);

    static KanaConverter()
    {
        LoadRomajiTable(ReadData("JapInput.jp.data", "jp.data"));
        LoadKanaPairs(ReadData("JapInput.hira_kake.data", "hira_kake.data"));
    }

    /// <summary>表中收录的罗马音条目数量 (自检用).</summary>
    public static int RomajiEntryCount => RomajiToKana.Count;

    /// <summary>日文/中日韩统一表意文字区段, 与原实现的 isJP_word 一致.</summary>
    public static bool IsJapanese(char c) => c >= '\u0800' && c <= '\u4E00';

    /// <summary>首个非假名(即罗马音)字符的下标, 全是假名时返回 -1.</summary>
    public static int FirstRomajiIndex(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (!IsJapanese(text[i]))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>平假名 / 片假名互换, 表外的字符原样保留.</summary>
    public static string ChangeKanaType(string text, KanaType type)
    {
        var map = type == KanaType.Hiragana ? KatakanaToHiragana : HiraganaToKatakana;
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            builder.Append(map.TryGetValue(c, out var converted) ? converted : c);
        }

        return builder.ToString();
    }

    /// <summary>
    /// 把 "前缀假名 + 尾部罗马音" 整体转成指定假名, 用于提示列表.
    /// 例: <c>ConvertTrailingRomaji("かka", Katakana)</c> → <c>カカ</c>
    /// </summary>
    public static string ConvertTrailingRomaji(string text, KanaType type)
    {
        var index = FirstRomajiIndex(text);
        if (index < 0)
        {
            // 全是假名: 不做罗马音替换, 只切换假名类型
            index = text.Length;
        }

        var raw = text[index..];
        var converted = RomajiToKana.TryGetValue(raw, out var kana) ? kana : string.Empty;
        var result = index > 0 ? text[..index] + converted : converted;
        return ChangeKanaType(result, type);
    }

    /// <summary>
    /// 输入框中使用的即时替换: 尾部罗马音能完整匹配时才替换.
    /// 无法匹配时返回 <c>null</c> (调用方保持原文).
    /// </summary>
    public static string? ReplaceTrailingRomaji(string text)
    {
        var index = FirstRomajiIndex(text);
        if (index < 0)
        {
            return null;
        }

        var raw = text[index..];
        if (!RomajiToKana.TryGetValue(raw, out var kana))
        {
            return null;
        }

        return text[..index] + kana;
    }

    /// <summary>提示列表内容: 依次为片假名、平假名; 都为空时返回 <c>null</c>.</summary>
    public static (string Katakana, string Hiragana)? GetHints(string text)
    {
        var hiragana = ConvertTrailingRomaji(text, KanaType.Hiragana);
        var katakana = ChangeKanaType(hiragana, KanaType.Katakana);
        if (hiragana.Length == 0 && katakana.Length == 0)
        {
            return null;
        }

        return (katakana, hiragana);
    }

    private static void LoadRomajiTable(string content)
    {
        RomajiToKana.Clear();
        foreach (var line in content.Split('\n'))
        {
            var match = EntryPattern.Match(line.Trim());
            if (!match.Success)
            {
                continue;
            }

            // 与原实现一致: 同一罗马音重复出现时, 后出现的覆盖前面的
            RomajiToKana[match.Groups[2].Value] = match.Groups[1].Value;
        }
    }

    private static void LoadKanaPairs(string content)
    {
        HiraganaToKatakana.Clear();
        KatakanaToHiragana.Clear();
        foreach (var line in content.Split('\n'))
        {
            var trimmed = line.TrimEnd('\r');
            if (trimmed.Length < 3)
            {
                continue;
            }

            var hiragana = trimmed[0];
            var katakana = trimmed[2];
            HiraganaToKatakana[hiragana] = katakana;
            KatakanaToHiragana[katakana] = hiragana;
        }
    }

    private static string ReadData(string logicalName, string fileName)
    {
        var assembly = typeof(KanaConverter).Assembly;
        using (var stream = assembly.GetManifestResourceStream(logicalName))
        {
            if (stream is not null)
            {
                using var reader = new StreamReader(stream, Encoding.UTF8);
                return reader.ReadToEnd();
            }
        }

        // 资源缺失时的兜底: 直接从磁盘读取 (方便调试 / 二次开发)
        foreach (var candidate in EnumerateCandidatePaths(fileName))
        {
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate, Encoding.UTF8);
            }
        }

        throw new FileNotFoundException($"找不到数据文件 {fileName}");
    }

    private static IEnumerable<string> EnumerateCandidatePaths(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 5 && dir is not null; i++, dir = dir.Parent)
        {
            yield return Path.Combine(dir.FullName, "tool", fileName);
        }
    }
}
