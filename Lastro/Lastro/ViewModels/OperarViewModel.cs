using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lastro.Models;
using Lastro.Services;

namespace Lastro.ViewModels;

public partial class OperarViewModel(GestaoService svc) : ObservableObject
{
    public ObservableCollection<OperacaoItem> Operacoes { get; } = [];

    [ObservableProperty] int contratos = 1;
    [ObservableProperty] double pontos = 50;
    [ObservableProperty] string? obs;
    [ObservableProperty] int contratosSugeridos;
    [ObservableProperty] bool lossHoje;
    [ObservableProperty] string resumoHoje = "";
    [ObservableProperty] double resultadoHoje;
    [ObservableProperty] Color corHoje = Paleta.Texto;
    [ObservableProperty] string alvoTexto = "";

    [RelayCommand]
    async Task Carregar()
    {
        var e = await svc.CalcularAsync();
        ContratosSugeridos = e.Contratos;
        Contratos = e.Contratos;            // recalcula a cada operação: pode subir no meio do dia
        Pontos = e.Config.PontosAlvoOperacao;
        AlvoTexto = $"Alvo {e.Config.PontosAlvoOperacao:0} pts: {e.Config.PontosAlvoOperacao * e.Config.ValorPonto * e.Contratos:C} com {e.Contratos} contrato(s)";
        LossHoje = e.LossHoje;
        ResultadoHoje = e.ResultadoHoje;
        CorHoje = Paleta.DoResultado(e.ResultadoHoje);
        ResumoHoje = $"Hoje: {e.OpsHoje} operações, {e.PontosHoje:+0;-0;0} pts";

        Operacoes.Clear();
        foreach (var o in await svc.OperacoesDoDiaAsync(DateTime.Today))
            Operacoes.Add(new OperacaoItem(o, Excluir));
    }

    [RelayCommand]
    void UsarPontos(string p) => Pontos = double.Parse(p, System.Globalization.CultureInfo.InvariantCulture);

    [RelayCommand] Task Green() => Registrar(Math.Abs(Pontos));
    [RelayCommand] Task Loss() => Registrar(-Math.Abs(Pontos));

    async Task Registrar(double pts)
    {
        if (Contratos < 1 || pts == 0) return;
        await svc.RegistrarOperacaoAsync(Contratos, pts, string.IsNullOrWhiteSpace(Obs) ? null : Obs.Trim());
        Obs = null;
        await Carregar();
    }

    async Task Excluir(Operacao o)
    {
        if (!await Shell.Current.DisplayAlertAsync("Excluir operação", $"Excluir a operação das {o.DataHora:HH:mm}?", "Excluir", "Cancelar")) return;
        await svc.ExcluirOperacaoAsync(o);
        await Carregar();
    }
}
