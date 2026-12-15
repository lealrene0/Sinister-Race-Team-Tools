using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lastro.Services;

namespace Lastro.ViewModels;

public partial class GastosViewModel(GestaoService svc) : ObservableObject
{
    public ObservableCollection<VencimentoItem> Itens { get; } = [];

    [ObservableProperty] double totalMes;
    [ObservableProperty] double pendente;
    [ObservableProperty] string novoNome = "";
    [ObservableProperty] double novoValor;
    [ObservableProperty] int novoDia = 30;
    [ObservableProperty] bool novoProximoMes;

    [RelayCommand]
    async Task Carregar()
    {
        var lista = await svc.VencimentosTelaAsync();
        var hoje = DateTime.Today;
        Itens.Clear();
        foreach (var v in lista) Itens.Add(new VencimentoItem(v, Alternar, Encerrar));
        TotalMes = lista.Where(v => v.Data.Year == hoje.Year && v.Data.Month == hoje.Month).Sum(v => v.Gasto.Valor);
        Pendente = lista.Where(v => !v.Pago).Sum(v => v.Gasto.Valor);
    }

    async Task Alternar(Vencimento v)
    {
        await svc.AlternarPagamentoAsync(v);
        await Carregar();
    }

    async Task Encerrar(Vencimento v)
    {
        if (!await Shell.Current.DisplayAlertAsync("Remover gasto",
                $"Parar de cobrar {v.Gasto.Nome} a partir deste vencimento?", "Remover", "Cancelar")) return;
        await svc.EncerrarGastoAsync(v);
        await Carregar();
    }

    [RelayCommand]
    async Task Adicionar()
    {
        if (string.IsNullOrWhiteSpace(NovoNome) || NovoValor <= 0) return;
        await svc.AdicionarGastoAsync(NovoNome.Trim(), NovoValor, Math.Clamp(NovoDia, 1, 31), NovoProximoMes);
        NovoNome = ""; NovoValor = 0; NovoDia = 30; NovoProximoMes = false;
        await Carregar();
    }
}
