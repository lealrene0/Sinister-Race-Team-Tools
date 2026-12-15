using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lastro.Models;
using Lastro.Services;

namespace Lastro.ViewModels;

public partial class MetasViewModel(GestaoService svc) : ObservableObject
{
    public ObservableCollection<EtapaItem> Itens { get; } = [];

    [ObservableProperty] string rodape = "";

    [RelayCommand]
    async Task Carregar()
    {
        var e = await svc.CalcularAsync();
        Itens.Clear();
        foreach (var i in e.Etapas) Itens.Add(new EtapaItem(i, Salvar, Comprei, Excluir));
        Rodape = $"Projeção com {e.Config.PontosLiquidosDiaProjecao:0} pts líquidos por dia e {e.Config.CapitalPorContrato:C} por contrato. Ajuste na aba Config.";
    }

    async Task Salvar(EtapaItem it)
    {
        var et = it.Etapa;
        et.Nome = string.IsNullOrWhiteSpace(it.Nome) ? et.Nome : it.Nome.Trim();
        if (it.EhCapital) et.Contratos = Math.Max(1, (int)it.Alvo);
        else et.Valor = Math.Max(0, it.Alvo);
        await svc.SalvarEtapaAsync(et);
        await Carregar();
    }

    async Task Comprei(EtapaItem it)
    {
        if (!await Shell.Current.DisplayAlertAsync("Registrar compra",
                $"Registrar a compra de {it.Etapa.Nome} ({it.Etapa.Valor:C})? O valor sai do saldo.", "Registrar", "Cancelar")) return;
        await svc.ConcluirMaterialAsync(it.Etapa);
        await Carregar();
    }

    async Task Excluir(EtapaItem it)
    {
        if (!await Shell.Current.DisplayAlertAsync("Excluir etapa", $"Excluir {it.Etapa.Nome}?", "Excluir", "Cancelar")) return;
        await svc.ExcluirEtapaAsync(it.Etapa);
        await Carregar();
    }

    [RelayCommand]
    async Task NovaCapital() { await svc.AdicionarEtapaAsync(TipoEtapa.Capital); await Carregar(); }

    [RelayCommand]
    async Task NovaMaterial() { await svc.AdicionarEtapaAsync(TipoEtapa.Material); await Carregar(); }
}
