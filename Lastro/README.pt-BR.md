**🇧🇷 Português** · [🇬🇧 English](README.md)

# Lastro

App Android para controlar capital de operações day trade: quanto você tem,
quantos contratos pode operar, quanto já saiu para as contas do mês e quanto
falta para as metas de equipamento.

Feito em .NET MAUI (net10.0-android), roda offline, sem conta e sem internet.

## Por que "Lastro"

Lastro é o que dá sustento — o capital que segura a operação. O app existe para
você saber, a qualquer momento, **quanto do seu saldo é realmente livre** e
quanto já está comprometido com contas, reserva e metas.

## As cinco abas

| Aba | O que faz |
|---|---|
| **Painel** | visão consolidada: saldo, contratos, o que está comprometido |
| **Operar** | registra o resultado do dia |
| **Gastos** | contas do mês, pagas e a pagar |
| **Metas** | quanto falta para cada equipamento |
| **Config** | capital inicial, capital por contrato, taxas |

## As regras de cálculo

Estas são as regras que o app aplica — escritas aqui para não ficarem
escondidas no código:

- **Saldo** = capital inicial + resultado das operações + aportes − retiradas
  (gastos pagos e compras)
- **Gastos do mês ainda não pagos ficam reservados** e não contam para subir
  contratos
- **Contratos** = capital livre ÷ capital por contrato, limitado pelo teto da
  etapa atual. Recalcula a cada operação registrada, então sobe no meio do dia
- **Etapa de capital** fecha sozinha ao atingir o alvo
- **Meta material** enche só com o que passa do capital da etapa anterior. Se
  vier drawdown, a meta encolhe antes do capital de operação
- Botão **Comprei** tira o valor do saldo
- **Gastos com dia 30** vencem no último dia de fevereiro

## Modelo de dados

Em `Models/Entidades.cs`:

| Entidade | O que é |
|---|---|
| `Operacao` | um dia operado: resultado, data |
| `GastoFixo` | uma conta recorrente: valor, dia de vencimento |
| `Movimentacao` | aporte ou retirada |
| `Etapa` | faixa de capital com seu teto de contratos |
| `Config` | capital inicial, capital por contrato, taxas |

Banco local em `Data/AppDatabase.cs` (SQLite).

## Primeiro uso

1. Aba **Config**: capital inicial, capital exigido por contrato, taxas
2. Aba **Metas**: os valores reais dos equipamentos (ex.: G29, GPU)
3. Aba **Gastos**: as contas do mês
4. A partir daí, abra **Operar** todo dia e registre o resultado

## Requisitos

- Android 8.0 (API 24) ou superior
- .NET SDK 10 com workload MAUI

## Compilar e rodar

Abra `Lastro.slnx` no Visual Studio, ou com o celular plugado (depuração USB
ligada):

```bash
dotnet build Lastro/Lastro.csproj -t:Run -f net10.0-android
```

Pacote: `com.reneleal.lastro`, versão 1.0, formato APK.

## Estrutura

```
Lastro/
├── Lastro.csproj           net10.0-android, MAUI
├── App.xaml(.cs)
├── AppShell.xaml(.cs)
├── MauiProgram.cs
├── Models/Entidades.cs     as 5 entidades
├── Data/AppDatabase.cs     SQLite
├── Services/GestaoService.cs   a lógica de cálculo
├── Views/
│   ├── PainelPage.xaml
│   ├── OperarPage.xaml
│   ├── GastosPage.xaml
│   ├── MetasPage.xaml
│   └── ConfigPage.xaml
├── ViewModels/             um por tela + Paleta.cs (cores)
└── Platforms/Android/
```

## Licença

MIT.
