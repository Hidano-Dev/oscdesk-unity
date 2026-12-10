using System;
using System.Collections.Generic;

namespace OscDesk.Receiver
{
    public readonly struct OscBindingWarning
    {
        /// <summary>
        /// A2 アドレスが不正 / A3 同じアドレスと型の重複 / A4 リスナー未設定。
        /// 定義 JSON と比べた A1・A5〜A7 は、定義の読み取りと一緒に撤去した(D-184。番号は詰めない)。
        /// </summary>
        public string Code { get; }
        public string Address { get; }
        public string Message { get; }

        public OscBindingWarning(string code, string address, string message)
        {
            Code = code;
            Address = address;
            Message = message;
        }
    }

    /// <summary>対応表の検査(A2〜A4)。インスペクタと有効化のときに使う。</summary>
    public static class OscBindingAudit
    {
        public static List<OscBindingWarning> Audit(IReadOnlyList<OscBindingRow> rows)
        {
            var warnings = new List<OscBindingWarning>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var row in rows)
            {
                if (!IsValidAddress(row.Address))
                {
                    warnings.Add(new OscBindingWarning("A2", row.Address,
                        "アドレスが不正です(空、/ で始まらない、空白やワイルドカードを含む、または /sys・/oscdesk 配下): \"" + row.Address + "\""));
                    continue;
                }

                if (!seen.Add(row.Address + "|" + row.Kind))
                {
                    warnings.Add(new OscBindingWarning("A3", row.Address,
                        "同じアドレスと型の行が重複しています: " + OscDispatcher.Describe(row)));
                }

                if (row.ListenerCount == 0)
                {
                    warnings.Add(new OscBindingWarning("A4", row.Address,
                        "イベントに関数が登録されていません: " + OscDispatcher.Describe(row)));
                }
            }

            return warnings;
        }

        public static bool IsValidAddress(string address)
        {
            if (string.IsNullOrEmpty(address) || address[0] != '/' || address.Length == 1)
            {
                return false;
            }

            foreach (var c in address)
            {
                if (char.IsWhiteSpace(c) || c == '*' || c == '?' || c == '[' || c == ']' || c == '{' || c == '}' || c == ',')
                {
                    return false;
                }
            }

            if (address.EndsWith("/", StringComparison.Ordinal) || address.Contains("//"))
            {
                return false;
            }

            return !IsUnder(address, "/sys") && !IsUnder(address, "/oscdesk");
        }

        private static bool IsUnder(string address, string prefix)
        {
            return address == prefix || address.StartsWith(prefix + "/", StringComparison.Ordinal);
        }
    }
}
