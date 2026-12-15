using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SinisterHeadTracker.Core
{
    /// <summary>
    /// Editor mínimo de arquivos .ini no formato do QSettings (Qt), que é o
    /// formato que o opentrack usa pros perfis (ini\default.ini) e pro
    /// globals.ini. Só troca as chaves que pedimos - todo o resto do arquivo
    /// (configuração de câmera, curvas, filtro etc. que você fez no opentrack)
    /// fica intacto.
    ///
    /// O escape de texto imita o QSettingsPrivate::iniEscapedString do Qt 6:
    /// caracteres de controle viram \xNN e, logo depois de um \xNN, qualquer
    /// dígito hexadecimal (0-9, a-f) também precisa virar \xNN - senão o Qt,
    /// ao ler, "engole" esse caractere como parte do número anterior.
    /// </summary>
    internal sealed class OpenTrackIni
    {
        private readonly string _path;
        private readonly List<string> _lines;

        private OpenTrackIni(string path, List<string> lines)
        {
            _path = path;
            _lines = lines;
        }

        public static OpenTrackIni Load(string path)
        {
            var lines = File.Exists(path)
                ? new List<string>(File.ReadAllLines(path, Encoding.UTF8))
                : new List<string>();
            return new OpenTrackIni(path, lines);
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            // UTF-8 sem BOM (é o que o Qt 6 escreve e espera).
            File.WriteAllLines(_path, _lines, new UTF8Encoding(false));
        }

        /// <summary>Valor cru (ainda escapado) de uma chave, ou null se não existir.</summary>
        public string? GetRaw(string section, string key)
        {
            int start = FindSection(section);
            if (start < 0) return null;
            for (int i = start + 1; i < _lines.Count && !IsSectionHeader(_lines[i]); i++)
            {
                if (TrySplit(_lines[i], out string k, out string v) && k == key)
                    return v;
            }
            return null;
        }

        public string? GetString(string section, string key)
        {
            string? raw = GetRaw(section, key);
            return raw == null ? null : Unescape(raw);
        }

        public void SetRaw(string section, string key, string rawValue)
        {
            int start = FindSection(section);
            if (start < 0)
            {
                if (_lines.Count > 0 && _lines[_lines.Count - 1].Trim().Length != 0)
                    _lines.Add("");
                _lines.Add("[" + section + "]");
                _lines.Add(key + "=" + rawValue);
                return;
            }

            int lastKeyLine = start;
            for (int i = start + 1; i < _lines.Count && !IsSectionHeader(_lines[i]); i++)
            {
                if (TrySplit(_lines[i], out string k, out _))
                {
                    if (k == key)
                    {
                        _lines[i] = key + "=" + rawValue;
                        return;
                    }
                    lastKeyLine = i;
                }
            }
            _lines.Insert(lastKeyLine + 1, key + "=" + rawValue);
        }

        /// <summary>Apaga uma chave (o opentrack volta a usar o valor padrão dela).</summary>
        public void Remove(string section, string key)
        {
            int start = FindSection(section);
            if (start < 0) return;
            for (int i = start + 1; i < _lines.Count && !IsSectionHeader(_lines[i]); i++)
            {
                if (TrySplit(_lines[i], out string k, out _) && k == key)
                {
                    _lines.RemoveAt(i);
                    return;
                }
            }
        }

        public void SetDouble(string section, string key, double value) =>
            SetRaw(section, key, value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));

        public void SetString(string section, string key, string value) => SetRaw(section, key, Escape(value));
        public void SetInt(string section, string key, int value) => SetRaw(section, key, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        public void SetBool(string section, string key, bool value) => SetRaw(section, key, value ? "true" : "false");

        private int FindSection(string section)
        {
            string header = "[" + section + "]";
            for (int i = 0; i < _lines.Count; i++)
                if (_lines[i].Trim() == header)
                    return i;
            return -1;
        }

        private static bool IsSectionHeader(string line)
        {
            string t = line.Trim();
            return t.StartsWith("[") && t.EndsWith("]");
        }

        private static bool TrySplit(string line, out string key, out string value)
        {
            key = value = "";
            int eq = line.IndexOf('=');
            if (eq <= 0) return false;
            key = line.Substring(0, eq).Trim();
            value = line.Substring(eq + 1).Trim();
            return true;
        }

        private static bool IsHexDigit(char c) =>
            (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

        /// <summary>Mesma lógica do QSettingsPrivate::iniEscapedString (Qt 6).</summary>
        public static string Escape(string str)
        {
            var sb = new StringBuilder(str.Length * 2);
            bool needsQuotes = false;
            bool escapeNextIfDigit = false;

            foreach (char ch in str)
            {
                if (ch == ';' || ch == ',' || ch == '=')
                    needsQuotes = true;

                if (escapeNextIfDigit && IsHexDigit(ch))
                {
                    sb.Append("\\x").Append(((int)ch).ToString("x"));
                    continue; // continua escapando enquanto vierem dígitos hex
                }
                escapeNextIfDigit = false;

                switch (ch)
                {
                    case '\0': sb.Append("\\0"); escapeNextIfDigit = true; break;
                    case '\a': sb.Append("\\a"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\v': sb.Append("\\v"); break;
                    case '"':
                    case '\\':
                        sb.Append('\\').Append(ch);
                        break;
                    default:
                        if (ch <= 0x1F)
                        {
                            sb.Append("\\x").Append(((int)ch).ToString("x"));
                            escapeNextIfDigit = true;
                        }
                        else
                        {
                            sb.Append(ch);
                        }
                        break;
                }
            }

            string result = sb.ToString();
            if (needsQuotes || (result.Length > 0 && (result[0] == ' ' || result[result.Length - 1] == ' ')))
                result = "\"" + result + "\"";
            return result;
        }

        /// <summary>Inverso do Escape (cobre o que o Qt escreve pra strings simples).</summary>
        public static string Unescape(string raw)
        {
            var sb = new StringBuilder(raw.Length);
            int i = 0;
            while (i < raw.Length)
            {
                char c = raw[i];
                if (c == '"') { i++; continue; } // aspas só delimitam
                if (c != '\\' || i + 1 >= raw.Length)
                {
                    sb.Append(c);
                    i++;
                    continue;
                }

                char n = raw[i + 1];
                i += 2;
                switch (n)
                {
                    case 'a': sb.Append('\a'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'v': sb.Append('\v'); break;
                    case 'x':
                    {
                        int val = 0;
                        while (i < raw.Length && IsHexDigit(raw[i]))
                        {
                            val = val * 16 + Convert.ToInt32(raw[i].ToString(), 16);
                            i++;
                        }
                        sb.Append((char)val);
                        break;
                    }
                    default:
                        if (n >= '0' && n <= '7')
                        {
                            int val = n - '0';
                            while (i < raw.Length && raw[i] >= '0' && raw[i] <= '7')
                            {
                                val = val * 8 + (raw[i] - '0');
                                i++;
                            }
                            sb.Append((char)val);
                        }
                        else
                        {
                            sb.Append(n); // \\  \"  \'  \?
                        }
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
