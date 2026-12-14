using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ResetCast;

internal sealed class J
{
    private readonly string text;
    private int pos;

    private J(string text) => this.text = text ?? throw new ArgumentNullException(nameof(text));

    internal static object Parse(string text)
    {
        var parser = new J(text);
        object value = parser.Value(0);
        parser.Space();
        if (parser.pos != text.Length) throw parser.Invalid();
        return value;
    }

    // 객체 키와 0부터 시작하는 배열 인덱스를 점으로 연결합니다.
    internal static object Get(object value, string path)
    {
        foreach (string key in path.Split('.'))
        {
            if (value is Dictionary<string, object> map)
            {
                if (!map.TryGetValue(key, out value)) return null;
            }
            else if (value is List<object> list &&
                     int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out int i) &&
                     i < list.Count)
                value = list[i];
            else
                return null;
        }
        return value;
    }

    private FormatException Invalid() => new FormatException("JSON @" + pos);
    private char Current => pos < text.Length ? text[pos] : '\0';

    private bool Take(char ch)
    {
        if (Current != ch) return false;
        pos++;
        return true;
    }

    private void Space()
    {
        while (Current is ' ' or '\t' or '\r' or '\n') pos++;
    }

    private object Value(int depth)
    {
        Space();
        switch (Current)
        {
            case '{':
                if (depth >= 64) throw Invalid();
                pos++;
                var map = new Dictionary<string, object>(StringComparer.Ordinal);
                Space();
                if (Take('}')) return map;
                do
                {
                    Space();
                    string key = ReadString();
                    Space();
                    if (!Take(':') || map.ContainsKey(key)) throw Invalid();
                    map.Add(key, Value(depth + 1));
                    Space();
                } while (Take(','));
                if (!Take('}')) throw Invalid();
                return map;
            case '[':
                if (depth >= 64) throw Invalid();
                pos++;
                var list = new List<object>();
                Space();
                if (Take(']')) return list;
                do
                {
                    list.Add(Value(depth + 1));
                    Space();
                } while (Take(','));
                if (!Take(']')) throw Invalid();
                return list;
            case '"': return ReadString();
            case 'n': Literal("null"); return null;
            case 't': Literal("true"); return true;
            case 'f': Literal("false"); return false;
            default: return Number();
        }
    }

    private void Literal(string token)
    {
        foreach (char ch in token)
            if (!Take(ch)) throw Invalid();
    }

    private void Digits()
    {
        int start = pos;
        while (Current is >= '0' and <= '9') pos++;
        if (start == pos) throw Invalid();
    }

    private double Number()
    {
        int start = pos;
        Take('-');
        if (!Take('0')) Digits();
        if (Take('.')) Digits();
        if (Take('e') || Take('E'))
        {
            if (!Take('+')) Take('-');
            Digits();
        }
        if (!double.TryParse(text.Substring(start, pos - start), NumberStyles.Float,
                             CultureInfo.InvariantCulture, out double value) || double.IsInfinity(value))
            throw Invalid();
        return value;
    }

    private string ReadString()
    {
        if (!Take('"')) throw Invalid();
        int start = pos;
        StringBuilder buffer = null;
        while (Current != '"')
        {
            if (Current < ' ') throw Invalid();
            if (Current != '\\')
            {
                pos++;
                continue;
            }

            buffer ??= new StringBuilder();
            buffer.Append(text, start, pos - start);
            pos++;
            char escape = Current;
            pos++;
            buffer.Append(escape switch
            {
                '"' or '\\' or '/' => escape,
                'b' => '\b',
                'f' => '\f',
                'n' => '\n',
                'r' => '\r',
                't' => '\t',
                'u' => Unicode(),
                _ => throw Invalid()
            });
            start = pos;
        }
        int count = pos++ - start;
        return buffer == null ? text.Substring(start, count) : buffer.Append(text, start, count).ToString();
    }

    private char Unicode()
    {
        int value = 0;
        for (int i = 0; i < 4; i++)
        {
            char ch = Current;
            int digit = ch switch
            {
                >= '0' and <= '9' => ch - '0',
                >= 'a' and <= 'f' => ch - 'a' + 10,
                >= 'A' and <= 'F' => ch - 'A' + 10,
                _ => throw Invalid()
            };
            pos++;
            value = 16 * value + digit;
        }
        return (char)value;
    }
}
