using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lastro.Services;

namespace Lastro.ViewModels;

public partial class PainelViewModel(GestaoService svc) : ObservableObject
{
    [ObservableProperty] bool ocupado;
    [ObservableProperty] double saldoLivre;
    [ObservableProperty] string detalheSaldo = "";
    [ObservableProperty] int contratos;
    [ObservableProperty] string contratosTexto = "";
    [ObservableProperty] string etapaNome = "";
    [ObservableProperty] double etapaProgresso;
    [ObservableProperty] string etapaTexto = "";
    [ObservableProperty] string projecaoTexto = "";
    [ObservableProperty] double resultadoHoje;
    [ObservableProperty] Color corHoje = Paleta.Texto;
    [ObservableProperty] string opsHojeTexto = "";
    [ObservableProperty] string pontosHojeTexto = "";
    [ObservableProperty] bool lossHoje;
    [ObservableProperty] double resultadoMes;
    [ObservableProperty] Color corMes = Paleta.Texto;
    [ObservableProperty] double pendentes;

    [RelayCommand]
    async Task Carregar()
    {
        // o RefreshView liga o Ocupado no puxão; ligar aqui redispara o Command
        try
        {
            var e = await svc.CalcularAsync();
            var c = e.Config;

            SaldoLivre = e.Livre;
            DetalheSaldo = $"Saldo {e.Saldo:C}, com {e.Pendente:C} reservado para gastos";

            Contratos = e.Contratos;
            double porOp = c.PontosAlvoOperacao * c.ValorPonto * e.Contratos;
            ContratosTexto = $"Teto da etapa: {e.Teto}. Cada operação de {c.PontosAlvoOperacao:0} pts vale {porOp:C}";

            var a = e.Atual;
            EtapaNome = a?.Etapa.Nome ?? "Todas as etapas concluídas";
            EtapaProgresso = a?.Progresso ?? 1;
            EtapaTexto = a is null ? "" : $"{a.Atual:C} de {a.Alvo:C} ({a.Progresso:P0})" + (a.PodeComprar ? ". Pronta pra comprar" : "");
            ProjecaoTexto = a is null ? "" :
                a.Pregoes is int p
                    ? $"Cerca de {p} pregões ({a.DataEstimada:dd/MM/yyyy}) a {c.PontosLiquidosDiaProjecao:0} pts líquidos por dia"
                    : "Sem projeção no ritmo configurado";

            ResultadoHoje = e.ResultadoHoje;
            CorHoje = Paleta.DoResultado(e.ResultadoHoje);
            OpsHojeTexto = $"{e.OpsHoje} operações (meta {c.OperacoesMinDia} a {c.OperacoesMaxDia})";
            PontosHojeTexto = $"{e.PontosHoje:+0;-0;0} pts (meta {c.OperacoesMinDia * c.PontosAlvoOperacao:0} a {c.OperacoesMaxDia * c.PontosAlvoOperacao:0})";
            LossHoje = e.LossHoje;

            ResultadoMes = e.ResultadoMes;
            CorMes = Paleta.DoResultado(e.ResultadoMes);
            Pendentes = e.Pendente;
        }
        finally { Ocupado = false; }
    }
}
