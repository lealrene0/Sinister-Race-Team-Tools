using SQLite;

namespace Lastro.Models;

public class Operacao
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    [Indexed] public DateTime DataHora { get; set; }
    public int Contratos { get; set; }
    public double Pontos { get; set; }      // +50 green, -x loss
    public double Custo { get; set; }       // taxas da operação (ida + volta)
    public double Resultado { get; set; }   // R$ líquido
    public string? Obs { get; set; }
}

public class GastoFixo
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public string Nome { get; set; } = "";
    public double Valor { get; set; }
    public int DiaVencimento { get; set; } = 30;   // meses curtos usam o último dia
    public DateTime InicioEm { get; set; }          // mês em que começa a cobrar
    public DateTime? FimEm { get; set; }            // último mês cobrado (null = sem fim)
}

public enum TipoMov { Aporte = 0, Retirada = 1 }

public class Movimentacao
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public DateTime Data { get; set; }
    public TipoMov Tipo { get; set; }
    public double Valor { get; set; }
    public string Descricao { get; set; } = "";
    public int? GastoFixoId { get; set; }   // pagamento de gasto fixo
    public string? MesRef { get; set; }     // "yyyy-MM"
    public int? EtapaId { get; set; }       // compra de meta material
}

public enum TipoEtapa { Capital = 0, Material = 1 }

public class Etapa
{
    [PrimaryKey, AutoIncrement] public int Id { get; set; }
    public int Ordem { get; set; }
    public TipoEtapa Tipo { get; set; }
    public string Nome { get; set; } = "";
    public int Contratos { get; set; }      // etapa de capital
    public double Valor { get; set; }       // meta material
    public DateTime? ConcluidaEm { get; set; }
}

public class Config
{
    [PrimaryKey] public int Id { get; set; } = 1;
    public double CapitalInicial { get; set; }
    public double CapitalPorContrato { get; set; } = 155;
    public double ValorPonto { get; set; } = 0.20;        // WIN: R$ 0,20 por ponto por contrato
    public double CustoPorContrato { get; set; }          // por lado; a operação cobra 2x
    public double PontosAlvoOperacao { get; set; } = 50;
    public int OperacoesMinDia { get; set; } = 5;
    public int OperacoesMaxDia { get; set; } = 10;
    public double PontosLiquidosDiaProjecao { get; set; } = 200;
    public DateTime DataInicio { get; set; }
}
