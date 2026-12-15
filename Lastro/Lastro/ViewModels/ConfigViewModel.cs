using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lastro.Models;
using Lastro.Services;

namespace Lastro.ViewModels;

public partial class ConfigViewModel(GestaoService svc) : ObservableObject
{
    [ObservableProperty] Config? cfg;
    [ObservableProperty] double valorMov;
    [ObservableProperty] string descMov = "";

    [ObservableProperty] Color cor30 = Paleta.Apagado;
    [ObservableProperty] Color cor50 = Paleta.Apagado;
    [ObservableProperty] string alvoTexto = "";

    [RelayCommand]
    async Task Carregar()
    {
        Cfg = await svc.ObterConfigAsync();
        AtualizarAlvo();
    }

    void AtualizarAlvo()
    {
        if (Cfg is null) return;
        Cor30 = Cfg.PontosAlvoOperacao == 30 ? Paleta.Latao : Paleta.Apagado;
        Cor50 = Cfg.PontosAlvoOperacao == 50 ? Paleta.Latao : Paleta.Apagado;
        AlvoTexto = $"{Cfg.PontosAlvoOperacao:0} pts = {Cfg.PontosAlvoOperacao * Cfg.ValorPonto:C} por contrato por operação";
    }

    // Troca o alvo por entrada e ajusta a projeção na mesma proporção (ex.: 200 pts/dia em 50 → 120 em 30)
    [RelayCommand]
    async Task DefinirAlvo(string pontos)
    {
        if (Cfg is null) return;
        double novo = double.Parse(pontos, System.Globalization.CultureInfo.InvariantCulture);
        if (Cfg.PontosAlvoOperacao > 0 && novo != Cfg.PontosAlvoOperacao)
            Cfg.PontosLiquidosDiaProjecao = Math.Round(Cfg.PontosLiquidosDiaProjecao * novo / Cfg.PontosAlvoOperacao);
        Cfg.PontosAlvoOperacao = novo;
        await svc.SalvarConfigAsync(Cfg);
        OnPropertyChanged(nameof(Cfg));
        AtualizarAlvo();
    }

    [RelayCommand]
    async Task Salvar()
    {
        if (Cfg is null) return;
        Cfg.DataInicio = new DateTime(Cfg.DataInicio.Year, Cfg.DataInicio.Month, 1);
        await svc.SalvarConfigAsync(Cfg);
        AtualizarAlvo();
        await Shell.Current.DisplayAlertAsync("Configurações", "Configurações salvas.", "OK");
    }

    [RelayCommand] Task Aporte() => Movimentar(TipoMov.Aporte);
    [RelayCommand] Task Retirada() => Movimentar(TipoMov.Retirada);

    async Task Movimentar(TipoMov tipo)
    {
        if (ValorMov <= 0) return;
        var desc = string.IsNullOrWhiteSpace(DescMov) ? (tipo == TipoMov.Aporte ? "Aporte" : "Retirada") : DescMov.Trim();
        await svc.MovimentarAsync(tipo, ValorMov, desc);
        await Shell.Current.DisplayAlertAsync(desc, $"{ValorMov:C} registrado.", "OK");
        ValorMov = 0; DescMov = "";
    }
}
