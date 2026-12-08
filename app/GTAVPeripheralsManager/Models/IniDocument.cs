using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace GTAVPeripheralsManager.Models;

/// <summary>
/// Order-preserving, comment-preserving INI file reader/writer.
/// Retains all header legends, section order, blank lines, and inline ';' / '#' comments.
/// </summary>
public sealed class IniDocument
{
    private enum LineKind { Raw, Section, KeyValue }

    private sealed class LineEntry
    {
        public LineKind Kind;
        public string RawText = "";
        public string Section = "";
        public string Key = "";
        public string Value = "";
        public string InlineComment = "";
        public int CommentColumn;
    }

    private readonly List<LineEntry> _lines = new();
    public string FilePath { get; private set; } = "";
    public string NewLine { get; private set; } = "\r\n";

    public static IniDocument Load(string path)
    {
        var doc = new IniDocument { FilePath = path };
        string content = File.ReadAllText(path, Encoding.UTF8);
        doc.NewLine = content.Contains("\r\n") ? "\r\n" : "\n";

        using var sr = new StringReader(content);
        string currentSection = "";
        string? line;
        while ((line = sr.ReadLine()) != null)
        {
            string trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed[0] == ';' || trimmed[0] == '#')
            {
                doc._lines.Add(new LineEntry { Kind = LineKind.Raw, RawText = line, Section = currentSection });
                continue;
            }
            if (trimmed[0] == '[')
            {
                int close = trimmed.IndexOf(']');
                currentSection = (close > 1 ? trimmed[1..close] : trimmed[1..]).Trim();
                doc._lines.Add(new LineEntry { Kind = LineKind.Section, RawText = line, Section = currentSection });
                continue;
            }
            int eq = line.IndexOf('=');
            if (eq < 0)
            {
                doc._lines.Add(new LineEntry { Kind = LineKind.Raw, RawText = line, Section = currentSection });
                continue;
            }

            string key = line[..eq].Trim();
            string rest = line[(eq + 1)..];
            SplitValueAndComment(rest, eq + 1, out string val, out string comment, out int commentCol);
            doc._lines.Add(new LineEntry
            {
                Kind = LineKind.KeyValue,
                RawText = line,
                Section = currentSection,
                Key = key,
                Value = val,
                InlineComment = comment,
                CommentColumn = commentCol
            });
        }
        return doc;
    }

    private static void SplitValueAndComment(string rest, int restStartCol, out string val, out string comment, out int commentCol)
    {
        bool inQuotes = false;
        for (int i = 0; i < rest.Length; i++)
        {
            char c = rest[i];
            if (c == '"') inQuotes = !inQuotes;
            else if (!inQuotes && (c == ';' || c == '#'))
            {
                val = rest[..i].Trim();
                if (val.Length >= 2 && val[0] == '"' && val[^1] == '"')
                    val = val[1..^1];
                comment = rest[i..].TrimEnd();
                commentCol = restStartCol + i;
                return;
            }
        }
        val = rest.Trim();
        if (val.Length >= 2 && val[0] == '"' && val[^1] == '"')
            val = val[1..^1];
        comment = "";
        commentCol = 0;
    }

    public string Serialize()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < _lines.Count; i++)
        {
            var e = _lines[i];
            if (e.Kind != LineKind.KeyValue)
            {
                sb.Append(e.RawText);
            }
            else
            {
                string left = $"{e.Key} = {e.Value}";
                if (!string.IsNullOrEmpty(e.InlineComment))
                {
                    int pad = Math.Max(1, e.CommentColumn - left.Length);
                    sb.Append(left).Append(' ', pad).Append(e.InlineComment);
                }
                else
                {
                    sb.Append(left);
                }
            }
            if (i + 1 < _lines.Count) sb.Append(NewLine);
        }
        sb.Append(NewLine);
        return sb.ToString();
    }

    public void Save(string? path = null)
    {
        string target = path ?? FilePath;
        WriteCopy(target);
        FilePath = target;
    }

    public void WriteCopy(string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(target))!);
        File.WriteAllText(target, Serialize(), new UTF8Encoding(false));
    }

    private LineEntry? FindEntry(string section, string key)
    {
        return _lines.FirstOrDefault(e =>
            e.Kind == LineKind.KeyValue &&
            e.Section.Equals(section, StringComparison.OrdinalIgnoreCase) &&
            e.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
    }

    public bool Has(string section, string key) => FindEntry(section, key) != null;

    public string GetString(string section, string key, string def = "")
        => FindEntry(section, key)?.Value ?? def;

    public int GetInt(string section, string key, int def = 0)
    {
        string s = GetString(section, key, "");
        if (string.IsNullOrWhiteSpace(s)) return def;
        s = s.Trim();
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(s[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hx))
            return hx;
        return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : def;
    }

    public float GetFloat(string section, string key, float def = 0f)
    {
        string s = GetString(section, key, "");
        return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : def;
    }

    public bool GetBool(string section, string key, bool def = false)
    {
        string s = GetString(section, key, "").Trim().ToLowerInvariant();
        return s switch
        {
            "1" or "true" or "yes" or "on" => true,
            "0" or "false" or "no" or "off" => false,
            _ => def
        };
    }

    public void SetString(string section, string key, string value, string? defaultComment = null)
    {
        var entry = FindEntry(section, key);
        if (entry != null)
        {
            entry.Value = value;
            return;
        }

        int secIdx = _lines.FindIndex(e =>
            e.Kind == LineKind.Section &&
            e.Section.Equals(section, StringComparison.OrdinalIgnoreCase));

        if (secIdx < 0)
        {
            if (_lines.Count > 0 && !string.IsNullOrWhiteSpace(_lines[^1].RawText))
                _lines.Add(new LineEntry { Kind = LineKind.Raw, RawText = "" });
            _lines.Add(new LineEntry { Kind = LineKind.Section, RawText = $"[{section}]", Section = section });
            secIdx = _lines.Count - 1;
        }

        // Insert right after the last non-blank entry in that section
        int insertIdx = secIdx + 1;
        int lastNonBlank = secIdx;
        while (insertIdx < _lines.Count && _lines[insertIdx].Kind != LineKind.Section)
        {
            if (!(_lines[insertIdx].Kind == LineKind.Raw && string.IsNullOrWhiteSpace(_lines[insertIdx].RawText)))
                lastNonBlank = insertIdx;
            insertIdx++;
        }

        _lines.Insert(lastNonBlank + 1, new LineEntry
        {
            Kind = LineKind.KeyValue,
            Section = section,
            Key = key,
            Value = value,
            InlineComment = defaultComment != null ? $"; {defaultComment}" : "",
            CommentColumn = 36
        });
    }

    public void SetInt(string section, string key, int value)
        => SetString(section, key, value.ToString(CultureInfo.InvariantCulture));

    public void SetHex(string section, string key, int value)
        => SetString(section, key, value < 0 ? value.ToString(CultureInfo.InvariantCulture) : $"0x{value:X2}");

    public void SetFloat(string section, string key, float value, string fmt = "0.##")
        => SetString(section, key, value.ToString(fmt, CultureInfo.InvariantCulture));

    public void SetBool(string section, string key, bool value)
        => SetString(section, key, value ? "true" : "false");

    public List<(string Key, string Value)> GetSectionPairs(string section)
    {
        return _lines
            .Where(e => e.Kind == LineKind.KeyValue && e.Section.Equals(section, StringComparison.OrdinalIgnoreCase))
            .Select(e => (e.Key, e.Value))
            .ToList();
    }

    public void ReplaceSectionPairs(string section, IEnumerable<(string Key, string Value)> pairs)
    {
        _lines.RemoveAll(e =>
            e.Kind == LineKind.KeyValue &&
            e.Section.Equals(section, StringComparison.OrdinalIgnoreCase));

        foreach (var (k, v) in pairs)
            SetString(section, k, v);
    }
}
