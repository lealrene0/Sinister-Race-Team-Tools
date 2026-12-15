**🇧🇷 Português** · [🇬🇧 English](README.md)

# MeuDashboardSimRacing (Sinister Dashboard Server)

Servidor de telemetria do iRacing. Lê os dados do simulador pela API do IRSDK,
serve tudo por WebSocket e aceita comandos de volta — assim um celular ou
tablet pode ser o painel do carro, e os botões do painel mexem no jogo.

## Por que existe

O iRacing mostra telemetria na tela do PC. Se você quer o painel no celular,
num segundo monitor ou num tablet colado no volante, precisa de alguém lendo o
IRSDK e publicando os dados. Esse alguém é este servidor.

## Como funciona

```
iRacing  →  IRSDKSharper  →  TelemetriaSinister  →  WebSocket (Fleck)
                                                          ↓
                                                    celular / tablet
                                                          ↓
                                          comando de volta (pit, TC, ABS…)
                                                          ↓
                                              InputSimulator → teclado
```

## O que faz

- Lê a telemetria do iRacing em tempo real pelo IRSDK
- Publica por WebSocket para vários clientes ao mesmo tempo
  (`ConcurrentDictionary` de conexões)
- Recebe comandos de volta e os traduz em teclas para o jogo
- **Cálculo de combustível automático**: litros para o fim, margem de voltas
  configurável, e preenchimento automático na parada
- Interface própria com botões Iniciar/Parar e ícone na bandeja

## Comandos aceitos

O contrato está em `DashSinister.Shared/Commands.cs` e é compartilhado entre
servidor e cliente, então os dois nunca divergem.

| Grupo | Comandos |
|---|---|
| Luzes | `FLASH` |
| Palhetas | `WIPERS` |
| Ignição | `STARTER_DOWN`, `STARTER_UP`, `IGNITION_DOWN`, `IGNITION_UP` |
| Ajudas | `TC_UP`, `TC_DOWN`, `ABS_UP`, `ABS_DOWN` |
| Freio | `BB_UP`, `BB_DOWN` |
| Pit | `PIT_LIMITER`, `PIT_FAST_REPAIR`, `PIT_AUTO_FUEL_TOGGLE`, `PIT_CLEAR_FUEL` |
| Carro | `TEAR_OFF`, `DASH_PAGE`, `TOGGLE_TIRES`, `COMPOUND_SLICK`, `COMPOUND_WET` |

## Requisitos

- Windows 10/11 x64
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download)
- iRacing instalado (o IRSDK vem com o jogo)
- Rede local — o celular precisa estar no mesmo Wi-Fi

## Compilar

```bash
dotnet build DashSinister.Server/DashSinister.Server.csproj -c Release
```

Instalador: Inno Setup com `DashSinisterServer_Setup.iss`.

## Estrutura

```
MeuDashboardSimRacing/
├── DashSinister.Server/
│   ├── Program.cs            entrada
│   ├── ServidorUI.cs         janela, botões, bandeja
│   ├── TelemetriaSinister.cs loop principal: IRSDK → WebSocket → comandos
│   └── Config.cs             portas, margens, tempos
├── DashSinister.Shared/
│   ├── Commands.cs           contrato dos comandos (fonte única)
│   └── TelemetryData.cs      formato dos dados enviados
└── DashSinisterServer_Setup.iss
```

## Dependências

| Pacote | Para quê |
|---|---|
| `IRSDKSharper` 1.1.4 | leitura do IRSDK do iRacing |
| `Fleck` 1.2.0 | servidor WebSocket |
| `InputSimulator` 1.0.4 | enviar teclas ao jogo |

## O cliente

O app Android que consome este servidor é o
[DashSinisterApp](../DashSinisterApp/), na pasta ao lado.

## Licença

MIT.
