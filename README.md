# Sinister Race Team — coleção de projetos

Conjunto de aplicativos desktop e Android feitos para sim racing (iRacing) e
controle financeiro pessoal. Todos em C#, Java ou JavaScript, sem serviços pagos
e sem contas obrigatórias.

| Projeto | Plataforma | O que é |
|---|---|---|
| [ApexFilter](ApexFilter/) | Windows (WinForms, .NET 10) | Filtro de curvas de volante via vJoy |
| [SinisterHeadTracker](SinisterHeadTracker/) | Windows (.NET 8) | Head tracking por webcam para o iRacing |
| [MeuDashboardSimRacing](MeuDashboardSimRacing/) | Windows (servidor) | Telemetria do iRacing por WebSocket |
| [DashSinisterApp](DashSinisterApp/) | Android (MAUI) | Painel de telemetria no celular |
| [SinisterSetupManager](SinisterSetupManager/) | Windows (.NET 8) | Organizador de setups do iRacing |
| [Lastro](Lastro/) | Android (MAUI) | Controle de capital e metas de trading |
| [CompoundIntraday](CompoundIntraday/) | Web + Android | Diário de trades e planejamento financeiro |
| [android-native](android-native/) | Android (Java) | Cliente MobileDesk: controle do PC pelo celular |

## Como este repositório está organizado

Cada pasta é um projeto **independente**: tem sua própria solução, seu próprio
`README.md` e compila sozinha. Não há solução única na raiz de propósito — assim
um projeto pode ser copiado para fora sem levar os outros.

## Requisitos gerais

- **Windows**: .NET SDK 8 (a maioria) ou .NET SDK 10 (ApexFilter, Lastro, DashSinisterApp)
- **Android**: Android Studio com SDK 35, JDK 17
- **Web (CompoundIntraday)**: Node.js 20+
- **Instaladores**: Inno Setup 6 (os arquivos `.iss` de cada projeto)

## O que não está aqui

Binários compilados, instaladores, pastas `bin/`, `obj/`, `publish/`, `dist/`,
`node_modules/` e o runtime do opentrack foram deixados de fora de propósito:
são gerados pelo build. Para gerar, veja o README de cada projeto.

## Licença

MIT — veja [LICENSE.txt](LICENSE.txt). O runtime do opentrack, usado pelo
SinisterHeadTracker, tem licença própria (ver `doc/3rdparty-notices` na
distribuição oficial do opentrack).

## Autor

Sinister Race Team / Rene Oliveira
