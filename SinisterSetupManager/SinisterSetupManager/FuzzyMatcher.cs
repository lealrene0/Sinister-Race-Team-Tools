#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace SinisterSetupManager
{
    public class FuzzyMatcher
    {
        // Distância de Levenshtein para correspondência aproximada
        public static int LevenshteinDistance(string s1, string s2)
        {
            if (string.IsNullOrEmpty(s1)) return string.IsNullOrEmpty(s2) ? 0 : s2.Length;
            if (string.IsNullOrEmpty(s2)) return s1.Length;

            int[,] d = new int[s1.Length + 1, s2.Length + 1];

            for (int i = 0; i <= s1.Length; i++)
                d[i, 0] = i;

            for (int j = 0; j <= s2.Length; j++)
                d[0, j] = j;

            for (int i = 1; i <= s1.Length; i++)
            {
                for (int j = 1; j <= s2.Length; j++)
                {
                    int cost = (s1[i - 1] == s2[j - 1]) ? 0 : 1;
                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost);
                }
            }

            return d[s1.Length, s2.Length];
        }

        // Similaridade baseada em distância de Levenshtein (0 a 1)
        public static double Similarity(string s1, string s2)
        {
            if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return 0;
            int maxLen = Math.Max(s1.Length, s2.Length);
            if (maxLen == 0) return 1;
            return 1.0 - (double)LevenshteinDistance(s1, s2) / maxLen;
        }

        // Normaliza texto para comparação
        public static string NormalizeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";

            // Remove acentos
            string normalized = text.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();

            foreach (char c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }

            // Converte para minúsculas e remove caracteres especiais
            string result = sb.ToString().ToLowerInvariant();
            result = System.Text.RegularExpressions.Regex.Replace(result, "[^a-z0-9]", "");

            return result;
        }

        // Verifica se contém substring aproximada
        public static bool ContainsApproximate(string text, string search, double threshold = 0.7)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(search)) return false;

            string normalizedText = NormalizeText(text);
            string normalizedSearch = NormalizeText(search);

            // Primeiro tenta correspondência exata
            if (normalizedText.Contains(normalizedSearch)) return true;

            // Tenta correspondência aproximada para cada substring
            for (int i = 0; i <= normalizedText.Length - normalizedSearch.Length; i++)
            {
                string substring = normalizedText.Substring(i, normalizedSearch.Length);
                double similarity = Similarity(substring, normalizedSearch);
                if (similarity >= threshold) return true;
            }

            return false;
        }

        // Encontra melhor correspondência em uma lista
        public static string FindBestMatch(string search, IEnumerable<string> candidates, double threshold = 0.6)
        {
            if (string.IsNullOrEmpty(search) || candidates == null) return null;

            string normalizedSearch = NormalizeText(search);
            string bestMatch = null;
            double bestScore = 0;

            foreach (var candidate in candidates)
            {
                if (string.IsNullOrEmpty(candidate)) continue;

                string normalizedCandidate = NormalizeText(candidate);

                // Correspondência exata
                if (normalizedCandidate == normalizedSearch)
                    return candidate;

                // Correspondência contém
                if (normalizedCandidate.Contains(normalizedSearch) || normalizedSearch.Contains(normalizedCandidate))
                {
                    double score = Math.Min(normalizedCandidate.Length, normalizedSearch.Length) /
                                   (double)Math.Max(normalizedCandidate.Length, normalizedSearch.Length);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestMatch = candidate;
                    }
                }

                // Correspondência aproximada
                double similarity = Similarity(normalizedCandidate, normalizedSearch);
                if (similarity > bestScore && similarity >= threshold)
                {
                    bestScore = similarity;
                    bestMatch = candidate;
                }
            }

            return bestMatch;
        }
    }
}