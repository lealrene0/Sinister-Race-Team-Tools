using SQLite;
using Lastro.Models;

namespace Lastro.Data;

public class AppDatabase
{
    readonly SQLiteAsyncConnection _db;
    readonly SemaphoreSlim _trava = new(1, 1);
    bool _pronto;

    public AppDatabase()
    {
        var caminho = Path.Combine(FileSystem.AppDataDirectory, "lastro.db3");
        _db = new SQLiteAsyncConnection(caminho,
            SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
    }

    public async Task<SQLiteAsyncConnection> ConexaoAsync()
    {
        if (_pronto) return _db;
        await _trava.WaitAsync();
        try
        {
            if (!_pronto)
            {
                await _db.CreateTablesAsync<Operacao, GastoFixo, Movimentacao, Etapa, Config>();
                if (await _db.Table<Config>().CountAsync() == 0) await SemearAsync();
                _pronto = true;
            }
        }
        finally { _trava.Release(); }
        return _db;
    }

    async Task SemearAsync()
    {
        var mes = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        await _db.InsertAsync(new Config { DataInicio = mes });

        await _db.InsertAllAsync(new[]
        {
            new GastoFixo { Nome = "Internet", Valor = 160, InicioEm = mes },
            new GastoFixo { Nome = "Luz", Valor = 200, InicioEm = mes },
            new GastoFixo { Nome = "Água", Valor = 90, InicioEm = mes },
            new GastoFixo { Nome = "Celular", Valor = 80, InicioEm = mes },
            new GastoFixo { Nome = "Assinaturas", Valor = 160, InicioEm = mes },
            new GastoFixo { Nome = "Moradia e alimentação", Valor = 1500, InicioEm = mes.AddMonths(1) },
        });

        // Valores de G29 e GPU são provisórios: ajuste na aba Metas
        await _db.InsertAllAsync(new[]
        {
            new Etapa { Ordem = 1, Tipo = TipoEtapa.Capital,  Nome = "Operar com 10 contratos", Contratos = 10 },
            new Etapa { Ordem = 2, Tipo = TipoEtapa.Material, Nome = "G29 novo", Valor = 2000 },
            new Etapa { Ordem = 3, Tipo = TipoEtapa.Capital,  Nome = "Operar com 30 contratos", Contratos = 30 },
            new Etapa { Ordem = 4, Tipo = TipoEtapa.Material, Nome = "GPU nova", Valor = 5000 },
        });
    }
}
