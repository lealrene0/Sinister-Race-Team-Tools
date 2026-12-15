#nullable disable
using System;

namespace SinisterSetupManager
{
    public class IRacingCalendar
    {
        // Calendário iRacing (baseado no padrão real observado)
        // Ajustado para: 06/09/2026 = W12, 07/09/2026 (segunda) = W13, depois = S04W01
        // Se 06/09/2026 = W12, então W01 começou 11 semanas antes = 19/06/2026
        private static readonly DateTime InicioSeason2026 = new DateTime(2026, 6, 19); // Início da temporada 2026
        private static readonly int SemanasPorSeason = 13; // 13 semanas por season

        public static (string Season, int Week) CalcularSeasonWeek(DateTime data)
        {
            // Calcular dias desde o início da temporada
            TimeSpan diferenca = data - InicioSeason2026;
            int diasTotais = (int)diferenca.TotalDays;

            // Calcular qual season estamos (cada 13 semanas = 1 season)
            int seasonAtual = (diasTotais / (SemanasPorSeason * 7)) + 1;
            int semanaAtual = ((diasTotais % (SemanasPorSeason * 7)) / 7) + 1;

            // Ajustar para garantir que está dentro dos limites válidos
            if (semanaAtual > SemanasPorSeason)
            {
                seasonAtual++;
                semanaAtual = 1;
            }

            // Ajuste especial: estamos começando da S03
            seasonAtual += 2; // Começar de S03 em vez de S01
            string seasonCodificada = seasonAtual < 10 ? $"26S{seasonAtual}" : $"27S{seasonAtual}";

            return (seasonCodificada, semanaAtual);
        }

        public static string GerarNomePastaExportacao()
        {
            (string season, int week) = CalcularSeasonWeek(DateTime.Now);
            return $"S{season.Substring(2, 2)}W{week.ToString("D2")}";
        }

        public static string GerarNomePastaExportacao(DateTime data)
        {
            (string season, int week) = CalcularWeek(data);
            return $"S{season.Substring(2, 2)}W{week.ToString("D2")}";
        }

        public static string ObterSeriePadrao(DateTime data)
        {
            // Se estiver na última semana da season, pode ser transição
            (string season, int week) = CalcularWeek(data);

            // Por padrão, usa GTS mas pode ser ajustado baseado em outras regras
            return "GTS";
        }

        private static (string Season, int Week) CalcularWeek(DateTime data)
        {
            TimeSpan diferenca = data - InicioSeason2026;
            int diasTotais = (int)diferenca.TotalDays;

            int seasonAtual = (diasTotais / (SemanasPorSeason * 7)) + 1;
            int semanaAtual = ((diasTotais % (SemanasPorSeason * 7)) / 7) + 1;

            if (semanaAtual > SemanasPorSeason)
            {
                seasonAtual++;
                semanaAtual = 1;
            }

            // Ajuste especial: estamos começando da S03
            seasonAtual += 2; // Começar de S03 em vez de S01
            string seasonCodificada = seasonAtual < 10 ? $"26S{seasonAtual}" : $"27S{seasonAtual}";

            return (seasonCodificada, semanaAtual);
        }
    }
}