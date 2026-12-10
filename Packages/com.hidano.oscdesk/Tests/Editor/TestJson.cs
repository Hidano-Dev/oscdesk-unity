using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OscDesk.Receiver.Tests
{
    /// <summary>
    /// テストが oscdesk の protocol/ の見本を読むための JSON の読み手。UnityEngine の JsonUtility は型の混じった配列を読めないので
    /// 自前で読む。オブジェクト → Dictionary、配列 → List、文字列 → string、数値 → double、true/false → bool、null → null。
    /// 壊れた JSON は FormatException。定義 JSON の読み取り(OscDefinitionReader)を撤去したとき(D-184)にそこから移した。
    /// </summary>
    internal static class TestJson
    {
        public static object Read(string json)
        {
            var reader = new Cursor(json ?? string.Empty);
            var value = reader.ReadValue();
            reader.ExpectEnd();
            return value;
        }

        private sealed class Cursor
        {
            private readonly string text;
            private int position;

            public Cursor(string text)
            {
                this.text = text;
            }

            public void ExpectEnd()
            {
                SkipWhitespace();
                if (position != text.Length)
                {
                    throw new FormatException("末尾に余分な文字があります(位置 " + position + ")。");
                }
            }

            public object ReadValue()
            {
                SkipWhitespace();
                if (position >= text.Length)
                {
                    throw new FormatException("入力が途中で終わっています。");
                }

                switch (text[position])
                {
                    case '{': return ReadObject();
                    case '[': return ReadArray();
                    case '"': return ReadString();
                    case 't': ExpectWord("true"); return true;
                    case 'f': ExpectWord("false"); return false;
                    case 'n': ExpectWord("null"); return null;
                    default: return ReadNumber();
                }
            }

            private Dictionary<string, object> ReadObject()
            {
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
                position++;
                SkipWhitespace();
                if (Peek() == '}')
                {
                    position++;
                    return result;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (Peek() != '"')
                    {
                        throw new FormatException("キーは文字列である必要があります(位置 " + position + ")。");
                    }

                    var key = ReadString();
                    SkipWhitespace();
                    Expect(':');
                    result[key] = ReadValue();
                    SkipWhitespace();
                    var next = Next();
                    if (next == '}')
                    {
                        return result;
                    }

                    if (next != ',')
                    {
                        throw new FormatException("オブジェクトの区切りが不正です(位置 " + (position - 1) + ")。");
                    }
                }
            }

            private List<object> ReadArray()
            {
                var result = new List<object>();
                position++;
                SkipWhitespace();
                if (Peek() == ']')
                {
                    position++;
                    return result;
                }

                while (true)
                {
                    result.Add(ReadValue());
                    SkipWhitespace();
                    var next = Next();
                    if (next == ']')
                    {
                        return result;
                    }

                    if (next != ',')
                    {
                        throw new FormatException("配列の区切りが不正です(位置 " + (position - 1) + ")。");
                    }
                }
            }

            private string ReadString()
            {
                Expect('"');
                var builder = new StringBuilder();
                while (true)
                {
                    var c = Next();
                    if (c == '"')
                    {
                        return builder.ToString();
                    }

                    if (c != '\\')
                    {
                        builder.Append(c);
                        continue;
                    }

                    var escaped = Next();
                    switch (escaped)
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (position + 4 > text.Length
                                || !int.TryParse(text.Substring(position, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
                            {
                                throw new FormatException("\\u エスケープが不正です(位置 " + position + ")。");
                            }

                            builder.Append((char)code);
                            position += 4;
                            break;
                        default:
                            throw new FormatException("未知のエスケープです(位置 " + (position - 1) + ")。");
                    }
                }
            }

            private double ReadNumber()
            {
                var start = position;
                while (position < text.Length && "+-0123456789.eE".IndexOf(text[position]) >= 0)
                {
                    position++;
                }

                if (position == start
                    || !double.TryParse(text.Substring(start, position - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                {
                    throw new FormatException("値が読めません(位置 " + start + ")。");
                }

                return value;
            }

            private void ExpectWord(string word)
            {
                if (position + word.Length > text.Length
                    || string.CompareOrdinal(text, position, word, 0, word.Length) != 0)
                {
                    throw new FormatException("値が読めません(位置 " + position + ")。");
                }

                position += word.Length;
            }

            private void Expect(char c)
            {
                if (Next() != c)
                {
                    throw new FormatException("'" + c + "' が必要です(位置 " + (position - 1) + ")。");
                }
            }

            private char Peek()
            {
                return position < text.Length ? text[position] : '\0';
            }

            private char Next()
            {
                if (position >= text.Length)
                {
                    throw new FormatException("入力が途中で終わっています。");
                }

                return text[position++];
            }

            private void SkipWhitespace()
            {
                while (position < text.Length && char.IsWhiteSpace(text[position]))
                {
                    position++;
                }
            }
        }
    }
}
