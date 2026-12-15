using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lastro.Models;
using Lastro.Services;

namespace Lastro.ViewModels;

public class OperacaoItem(Operacao op, Func<Operacao, Task> excluir)
{
    public string Hora => op.DataHora.ToString("HH:mm");
    public string Descricao => $"{op.Contratos} contrato(s), {op.Pontos:+0;-0;0} pts" + (string.IsNullOrWhiteSpace(op.Obs) ? "" : $" ({op.Obs})");
    public double Resultado => op.Resultado;
    public Color Cor => Paleta.DoResultado(op.Resultado);
    public IAsyncRelayCommand ExcluirCommand { get; } = new AsyncRelayCommand(() => excluir(op));
}

public class VencimentoItem(Vencimento v, Func<Vencimento, Task> alternar, Func<Vencimento, Task> encerrar)
{
    bool Atrasado => !v.Pago && v.Data < DateTime.Today;
    public string Nome => v.Gasto.Nome;
    public string DataTexto => $"Vence {v.Data:dd/MM}" + (Atrasado ? ", atrasado" : "");
    public double Valor => v.Gasto.Valor;
    public string Status => v.Pago ? "Pago" : "Pendente";
    public Color Cor => v.Pago ? Paleta.Ganho : Atrasado ? Paleta.Perda : Paleta.Latao;
    public string BotaoTexto => v.Pago ? "Desfazer" : "Pagar";
    public IAsyncRelayCommand AlternarCommand { get; } = new AsyncRelayCommand(() => alternar(v));
    public IAsyncRelayCommand EncerrarCommand { get; } = new AsyncRelayCommand(() => encerrar(v));
}

public partial class EtapaItem : ObservableObject
{
    readonly Func<EtapaItem, Task> _salvar, _comprei, _excluir;
    public EtapaInfo Info { get; }
    public Etapa Etapa => Info.Etapa;

    [ObservableProperty] string nome = "";
    [ObservableProperty] double alvo;

    public EtapaItem(EtapaInfo info, Func<EtapaItem, Task> salvar, Func<EtapaItem, Task> comprei, Func<EtapaItem, Task> excluir)
    {
        Info = info; _salvar = salvar; _comprei = comprei; _excluir = excluir;
        Nome = info.Etapa.Nome;
        Alvo = info.Etapa.Tipo == TipoEtapa.Capital ? info.Etapa.Contratos : info.Etapa.Valor;
    }

    public bool EhCapital => Etapa.Tipo == TipoEtapa.Capital;
    public bool Concluida => Etapa.ConcluidaEm is not null;
    public bool Editavel => !Concluida;
    public string TipoTexto => EhCapital ? "Etapa de capital" : "Meta material";
    public string RotuloAlvo => EhCapital ? "Contratos" : "Valor (R$)";
    public double Progresso => Info.Progresso;
    public string Status => Info.Status;
    public Color CorStatus => Concluida ? Paleta.Ganho : Info.PodeComprar ? Paleta.Latao : Info.EhAtual ? Paleta.Texto : Paleta.Apagado;
    public bool PodeComprar => Info.PodeComprar;

    public string ProgressoTexto => Concluida
        ? $"Concluída em {Etapa.ConcluidaEm:dd/MM/yyyy}"
        : $"{Info.Atual:C} de {Info.Alvo:C} ({Info.Progresso:P0})";

    public string ProjecaoTexto => Concluida ? "" :
        Info.Pregoes is int p
            ? (p == 0 ? "Já atingível" : $"Projeção: cerca de {p} pregões, {Info.DataEstimada:dd/MM/yyyy}")
            : "Sem projeção no ritmo configurado";

    [RelayCommand] Task Salvar() => _salvar(this);
    [RelayCommand] Task Comprei() => _comprei(this);
    [RelayCommand] Task Excluir() => _excluir(this);
}
