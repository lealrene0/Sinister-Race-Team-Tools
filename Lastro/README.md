# Lastro

[🇧🇷 Português](README.pt-BR.md) · **🇬🇧 English**

Android app to manage trading capital: how much you have, how many contracts you
can trade, how much has already gone to the month's bills, and how far you are
from your equipment goals.

Built with .NET MAUI (net10.0-android). Runs offline, no account, no internet.

## Why "Lastro"

*Lastro* is ballast — what keeps a ship steady. In this app it is the capital
that holds the operation up. The app exists so you know, at any moment, **how
much of your balance is actually free** and how much is already committed to
bills, reserve and goals.

## The five tabs

| Tab | What it does |
|---|---|
| **Painel** (dashboard) | consolidated view: balance, contracts, what is committed |
| **Operar** (trade) | records the day's result |
| **Gastos** (expenses) | the month's bills, paid and to pay |
| **Metas** (goals) | how far from each piece of equipment |
| **Config** | starting capital, capital per contract, fees |

## The calculation rules

These are the rules the app applies — written down here so they are not hidden
inside the code:

- **Balance** = starting capital + trading result + deposits − withdrawals
  (paid bills and purchases)
- **Unpaid bills of the month stay reserved** and do not count towards raising
  contracts
- **Contracts** = free capital ÷ capital per contract, capped by the current
  stage ceiling. Recalculated on every recorded trade, so it can rise mid-day
- A **capital stage** closes by itself when it hits its target
- An **equipment goal** fills only with what exceeds the previous stage's
  capital. If a drawdown comes, the goal shrinks before the trading capital
- The **Comprei** (bought) button takes the value out of the balance
- **Bills dated the 30th** fall due on the last day of February

## Data model

In `Models/Entidades.cs`:

| Entity | What it is |
|---|---|
| `Operacao` | one traded day: result, date |
| `GastoFixo` | a recurring bill: amount, due day |
| `Movimentacao` | a deposit or a withdrawal |
| `Etapa` | a capital band with its contract ceiling |
| `Config` | starting capital, capital per contract, fees |

Local database in `Data/AppDatabase.cs` (SQLite).

## First run

1. **Config** tab: starting capital, capital required per contract, fees
2. **Metas** tab: the real value of each piece of equipment (e.g. G29, GPU)
3. **Gastos** tab: the month's bills
4. From then on, open **Operar** every day and record the result

## Requirements

- Android 8.0 (API 24) or newer
- .NET SDK 10 with the MAUI workload

## Build and run

Open `Lastro.slnx` in Visual Studio, or with the phone plugged in (USB debugging
on):

```bash
dotnet build Lastro/Lastro.csproj -t:Run -f net10.0-android
```

Package: `com.reneleal.lastro`, version 1.0, APK format.

## Structure

```
Lastro/
├── Lastro.csproj           net10.0-android, MAUI
├── App.xaml(.cs)
├── AppShell.xaml(.cs)
├── MauiProgram.cs
├── Models/Entidades.cs     the 5 entities
├── Data/AppDatabase.cs     SQLite
├── Services/GestaoService.cs   the calculation logic
├── Views/
│   ├── PainelPage.xaml
│   ├── OperarPage.xaml
│   ├── GastosPage.xaml
│   ├── MetasPage.xaml
│   └── ConfigPage.xaml
├── ViewModels/             one per screen + Paleta.cs (colours)
└── Platforms/Android/
```

## License

MIT.
