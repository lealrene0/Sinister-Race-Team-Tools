using Lastro.Data;
using Lastro.Models;

namespace Lastro.Services;

public class Vencimento
{
    public required GastoFixo Gasto { get; init; }
    public DateTime Data { get; init; }
    public string MesRef => Data.ToString("yyyy-MM");
    public bool Pago { get; init; }
}

public class EtapaInfo
{
    public required Etapa Etapa { get; init; }
    public string Status { get; init; } = "";
    public double Atual { get; init; }
    public double Alvo { get; init; }
    public double Progresso => Alvo <= 0 ? 0 : Math.Clamp(Atual / Alvo, 0, 1);
    public bool EhAtual { get; init; }
    public bool PodeComprar { get; init; }
    public int? Pregoes { get; set; }
    public DateTime? DataEstimada { get; set; }
}

public class Estado
{
    public required Config Config { get; init; }
    public double Saldo { get; init; }
    public double Pendente { get; init; }
    public double Livre => Saldo - Pendente;
    public int Contratos { get; init; }
    public int Teto { get; init; }
    public List<EtapaInfo> Etapas { get; init; } = [];
    public EtapaInfo? Atual => Etapas.FirstOrDefault(e => e.EhAtual);
    public double ResultadoHoje { get; init; }
    public double PontosHoje { get; init; }
    public int OpsHoje { get; init; }
    public bool LossHoje { get; init; }
    public double ResultadoMes { get; init; }
}

public class GestaoService(AppDatabase banco)
{
    static DateTime PrimeiroDia(DateTime d) => new(d.Year, d.Month, 1);

    static DateTime DataVencimento(GastoFixo g, DateTime mes) =>
        new(mes.Year, mes.Month, Math.Clamp(g.DiaVencimento, 1, DateTime.DaysInMonth(mes.Year, mes.Month)));

    static bool Vigente(GastoFixo g, DateTime mes)
    {
        var m = PrimeiroDia(mes);
        return m >= PrimeiroDia(g.InicioEm) && (g.FimEm is null || m <= PrimeiroDia(g.FimEm.Value));
    }

    static List<Vencimento> Vencimentos(List<GastoFixo> gastos, List<Movimentacao> movs, DateTime de, DateTime ate)
    {
        var pagos = movs.Where(m => m.GastoFixoId is not null && m.MesRef is not null)
                        .Select(m => (m.GastoFixoId!.Value, m.MesRef!)).ToHashSet();
        var lista = new List<Vencimento>();
        for (var m = PrimeiroDia(de); m <= PrimeiroDia(ate); m = m.AddMonths(1))
            foreach (var g in gastos.Where(g => Vigente(g, m)))
                lista.Add(new Vencimento
                {
                    Gasto = g,
                    Data = DataVencimento(g, m),
                    Pago = pagos.Contains((g.Id, m.ToString("yyyy-MM")))
                });
        return lista;
    }

    // ---------- Estado geral ----------
    public async Task<Estado> CalcularAsync()
    {
        var db = await banco.ConexaoAsync();
        var cfg = await db.Table<Config>().FirstAsync();
        var ops = await db.Table<Operacao>().ToListAsync();
        var movs = await db.Table<Movimentacao>().ToListAsync();
        var etapas = await db.Table<Etapa>().OrderBy(e => e.Ordem).ToListAsync();
        var gastos = await db.Table<GastoFixo>().ToListAsync();
        double cpc = cfg.CapitalPorContrato > 0 ? cfg.CapitalPorContrato : 1;
        var hoje = DateTime.Today;

        double saldo = cfg.CapitalInicial + ops.Sum(o => o.Resultado)
            + movs.Where(m => m.Tipo == TipoMov.Aporte).Sum(m => m.Valor)
            - movs.Where(m => m.Tipo == TipoMov.Retirada).Sum(m => m.Valor);

        // gastos do mês (e atrasados) ficam reservados: não entram no cálculo de contratos
        double pendente = Vencimentos(gastos, movs, cfg.DataInicio, hoje).Where(v => !v.Pago).Sum(v => v.Gasto.Valor);
        double livre = saldo - pendente;

        var infos = new List<EtapaInfo>();
        int tetoBase = 1, teto = 1;
        double baseCap = 0;
        bool achouAtual = false;

        foreach (var e in etapas)
        {
            // etapa de capital fecha sozinha quando o capital livre chega no alvo
            if (!achouAtual && e.ConcluidaEm is null && e.Tipo == TipoEtapa.Capital && livre >= e.Contratos * cpc)
            {
                e.ConcluidaEm = DateTime.Now;
                await db.UpdateAsync(e);
            }

            if (e.ConcluidaEm is not null)
            {
                if (e.Tipo == TipoEtapa.Capital) { tetoBase = e.Contratos; baseCap = e.Contratos * cpc; }
                infos.Add(new EtapaInfo { Etapa = e, Status = "Concluída", Atual = 1, Alvo = 1 });
                continue;
            }

            if (!achouAtual)
            {
                achouAtual = true;
                bool cap = e.Tipo == TipoEtapa.Capital;
                double alvo = cap ? e.Contratos * cpc : e.Valor;
                // meta material só enche com o que sobra ACIMA do capital da etapa anterior
                double atual = cap ? Math.Max(0, livre) : Math.Max(0, livre - baseCap);
                teto = cap ? e.Contratos : tetoBase;
                bool pronta = !cap && atual >= alvo;
                infos.Add(new EtapaInfo
                {
                    Etapa = e, Atual = atual, Alvo = alvo, EhAtual = true, PodeComprar = pronta,
                    Status = pronta ? "Pronta pra comprar" : "Em andamento"
                });
                continue;
            }

            infos.Add(new EtapaInfo
            {
                Etapa = e, Status = "Aguardando",
                Alvo = e.Tipo == TipoEtapa.Capital ? e.Contratos * cpc : e.Valor
            });
        }
        if (!achouAtual) teto = tetoBase;

        int contratos = Math.Clamp((int)Math.Floor(Math.Max(0, livre) / cpc), 1, Math.Max(1, teto));

        Projetar(cfg, livre, infos.Where(i => i.Etapa.ConcluidaEm is null).ToList(), tetoBase, baseCap, gastos);

        var opsHoje = ops.Where(o => o.DataHora.Date == hoje).ToList();
        var inicioMes = PrimeiroDia(hoje);

        return new Estado
        {
            Config = cfg, Saldo = saldo, Pendente = pendente, Contratos = contratos, Teto = teto, Etapas = infos,
            ResultadoHoje = opsHoje.Sum(o => o.Resultado),
            PontosHoje = opsHoje.Sum(o => o.Pontos),
            OpsHoje = opsHoje.Count,
            LossHoje = opsHoje.Any(o => o.Resultado < 0),
            ResultadoMes = ops.Where(o => o.DataHora >= inicioMes).Sum(o => o.Resultado)
        };
    }

    // Simula pregão a pregão: pontos líquidos/dia fixos, contratos sobem com o capital,
    // gastos fixos descontados no vencimento, metas materiais compradas ao atingir.
    static void Projetar(Config cfg, double capital, List<EtapaInfo> pendentes, int tetoBase, double baseCap, List<GastoFixo> gastos)
    {
        if (pendentes.Count == 0 || cfg.PontosLiquidosDiaProjecao <= 0) return;
        double cpc = cfg.CapitalPorContrato > 0 ? cfg.CapitalPorContrato : 1;
        double cap = capital, bc = baseCap;
        int tb = tetoBase, pregoes = 0, idx = 0;
        var dia = DateTime.Today;
        var proxMes = PrimeiroDia(dia).AddMonths(1);   // mês atual já está reservado no capital livre

        while (idx < pendentes.Count && pregoes < 2500 && cap > 0)
        {
            while (idx < pendentes.Count)
            {
                var e = pendentes[idx].Etapa;
                bool ok = e.Tipo == TipoEtapa.Capital ? cap >= e.Contratos * cpc : cap - bc >= e.Valor;
                if (!ok) break;
                pendentes[idx].Pregoes = pregoes;
                pendentes[idx].DataEstimada = dia;
                if (e.Tipo == TipoEtapa.Capital) { tb = e.Contratos; bc = e.Contratos * cpc; }
                else cap -= e.Valor;
                idx++;
            }
            if (idx >= pendentes.Count) break;

            dia = dia.AddDays(1);
            if (dia >= proxMes)
                foreach (var g in gastos.Where(g => Vigente(g, dia) && DataVencimento(g, dia) == dia))
                    cap -= g.Valor;

            if (dia.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;

            pregoes++;
            var atual = pendentes[idx].Etapa;
            int teto = atual.Tipo == TipoEtapa.Capital ? atual.Contratos : tb;
            int c = Math.Clamp((int)Math.Floor(Math.Max(0, cap) / cpc), 1, Math.Max(1, teto));
            cap += cfg.PontosLiquidosDiaProjecao * cfg.ValorPonto * c
                 - c * cfg.CustoPorContrato * 2 * cfg.OperacoesMinDia;
        }
    }

    // ---------- Operações ----------
    public async Task RegistrarOperacaoAsync(int contratos, double pontos, string? obs)
    {
        var db = await banco.ConexaoAsync();
        var cfg = await db.Table<Config>().FirstAsync();
        double custo = contratos * cfg.CustoPorContrato * 2;
        await db.InsertAsync(new Operacao
        {
            DataHora = DateTime.Now, Contratos = contratos, Pontos = pontos, Custo = custo,
            Resultado = pontos * cfg.ValorPonto * contratos - custo, Obs = obs
        });
    }

    public async Task<List<Operacao>> OperacoesDoDiaAsync(DateTime dia)
    {
        var db = await banco.ConexaoAsync();
        var ini = dia.Date;
        var fim = ini.AddDays(1);
        return await db.Table<Operacao>().Where(o => o.DataHora >= ini && o.DataHora < fim)
                       .OrderByDescending(o => o.DataHora).ToListAsync();
    }

    public async Task ExcluirOperacaoAsync(Operacao o) => await (await banco.ConexaoAsync()).DeleteAsync(o);

    // ---------- Gastos fixos ----------
    public async Task<List<Vencimento>> VencimentosTelaAsync()
    {
        var db = await banco.ConexaoAsync();
        var cfg = await db.Table<Config>().FirstAsync();
        var gastos = await db.Table<GastoFixo>().ToListAsync();
        var movs = await db.Table<Movimentacao>().ToListAsync();
        var hoje = DateTime.Today;
        return Vencimentos(gastos, movs, cfg.DataInicio, hoje)
            .Where(v => (v.Data.Year == hoje.Year && v.Data.Month == hoje.Month) || !v.Pago)
            .OrderBy(v => v.Pago).ThenBy(v => v.Data).ToList();
    }

    public async Task AlternarPagamentoAsync(Vencimento v)
    {
        var db = await banco.ConexaoAsync();
        if (v.Pago)
        {
            var movs = (await db.Table<Movimentacao>().ToListAsync())
                .Where(m => m.GastoFixoId == v.Gasto.Id && m.MesRef == v.MesRef);
            foreach (var m in movs) await db.DeleteAsync(m);
        }
        else
        {
            await db.InsertAsync(new Movimentacao
            {
                Data = DateTime.Now, Tipo = TipoMov.Retirada, Valor = v.Gasto.Valor,
                Descricao = $"{v.Gasto.Nome} {v.MesRef}", GastoFixoId = v.Gasto.Id, MesRef = v.MesRef
            });
        }
    }

    public async Task AdicionarGastoAsync(string nome, double valor, int dia, bool proximoMes)
    {
        var db = await banco.ConexaoAsync();
        var mes = PrimeiroDia(DateTime.Today);
        await db.InsertAsync(new GastoFixo
        {
            Nome = nome, Valor = valor, DiaVencimento = dia, InicioEm = proximoMes ? mes.AddMonths(1) : mes
        });
    }

    // Remove a partir deste vencimento (se já pago, o mês fica mantido)
    public async Task EncerrarGastoAsync(Vencimento v)
    {
        var db = await banco.ConexaoAsync();
        v.Gasto.FimEm = v.Pago ? PrimeiroDia(v.Data) : PrimeiroDia(v.Data).AddMonths(-1);
        await db.UpdateAsync(v.Gasto);
    }

    // ---------- Etapas ----------
    public async Task SalvarEtapaAsync(Etapa e) => await (await banco.ConexaoAsync()).UpdateAsync(e);

    public async Task ExcluirEtapaAsync(Etapa e) => await (await banco.ConexaoAsync()).DeleteAsync(e);

    public async Task ConcluirMaterialAsync(Etapa e)
    {
        var db = await banco.ConexaoAsync();
        await db.InsertAsync(new Movimentacao
        {
            Data = DateTime.Now, Tipo = TipoMov.Retirada, Valor = e.Valor, Descricao = $"Compra: {e.Nome}", EtapaId = e.Id
        });
        e.ConcluidaEm = DateTime.Now;
        await db.UpdateAsync(e);
    }

    public async Task AdicionarEtapaAsync(TipoEtapa tipo)
    {
        var db = await banco.ConexaoAsync();
        var etapas = await db.Table<Etapa>().ToListAsync();
        int ordem = etapas.Count == 0 ? 1 : etapas.Max(e => e.Ordem) + 1;
        int ultimoTeto = etapas.Where(e => e.Tipo == TipoEtapa.Capital).Select(e => e.Contratos).DefaultIfEmpty(1).Max();
        await db.InsertAsync(tipo == TipoEtapa.Capital
            ? new Etapa { Ordem = ordem, Tipo = tipo, Nome = $"Operar com {ultimoTeto + 10} contratos", Contratos = ultimoTeto + 10 }
            : new Etapa { Ordem = ordem, Tipo = tipo, Nome = "Nova meta", Valor = 1000 });
    }

    // ---------- Config e movimentações ----------
    public async Task<Config> ObterConfigAsync() => await (await banco.ConexaoAsync()).Table<Config>().FirstAsync();

    public async Task SalvarConfigAsync(Config c) => await (await banco.ConexaoAsync()).UpdateAsync(c);

    public async Task MovimentarAsync(TipoMov tipo, double valor, string descricao) =>
        await (await banco.ConexaoAsync()).InsertAsync(new Movimentacao
        {
            Data = DateTime.Now, Tipo = tipo, Valor = valor, Descricao = descricao
        });
}
