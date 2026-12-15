**🇧🇷 Português** · [🇬🇧 English](README.md)

# Sinister Race Team — ferramentas para sim racing

Coleção de aplicativos desktop e Android feitos para sim racing (iRacing) e
controle financeiro pessoal. Todos em C#, Java ou JavaScript — sem serviços
pagos, sem conta obrigatória.

| Projeto | Plataforma | O que é |
|---|---|---|
| [ApexFilter](ApexFilter/) | Windows (WinForms, .NET 10) | Filtro de curvas de volante via vJoy |
| [SinisterHeadTracker](SinisterHeadTracker/) | Windows (.NET 8) | Head tracking por webcam para o iRacing |
| [MeuDashboardSimRacing](MeuDashboardSimRacing/) | Windows (servidor) | Telemetria do iRacing por WebSocket |
| [DashSinisterApp](DashSinisterApp/) | Android (MAUI) | Painel de telemetria no celular |
| [SinisterSetupManager](SinisterSetupManager/) | Windows (.NET 8) | Organizador de setups do iRacing |
| [Lastro](Lastro/) | Android (MAUI) | Controle de capital e metas de trading |
| [CompoundIntraday](CompoundIntraday/) | Web + Android | Diário de trades e planejamento financeiro |
| [android-native](android-native/) | Android (Java) | MobileDesk: controle do PC pelo celular |

## Como este repositório está organizado

Cada pasta é um projeto **independente**: tem sua própria solução, seu próprio
README e compila sozinha. Não há solução única na raiz de propósito — assim um
projeto pode ser copiado para fora sem levar os outros.

Todo projeto traz documentação em dois idiomas:

```
<Projeto>/
├── README.md         inglês
└── README.pt-BR.md   português
```

## Como as peças se encaixam

Dois dos projetos são um par e funcionam melhor juntos:

```
iRacing  →  MeuDashboardSimRacing (PC)  ──WebSocket──►  DashSinisterApp (celular)
                        ▲                                        │
                        └────────── comandos de volta ───────────┘
```

O `SinisterHeadTracker` e o `ApexFilter` são ferramentas independentes que se
ligam ao iRacing pela camada de entrada.

## Requisitos gerais

- **Windows**: .NET SDK 8 (maioria dos projetos) ou .NET SDK 10 (ApexFilter,
  Lastro, DashSinisterApp)
- **Android**: Android Studio com SDK 35, JDK 17
- **Web (CompoundIntraday)**: Node.js 20+
- **Instaladores**: Inno Setup 6 (os arquivos `.iss` de cada projeto)

## O que não está aqui

Binários compilados, instaladores, `bin/`, `obj/`, `publish/`, `dist/`,
`node_modules/` e o runtime do opentrack ficaram de fora de propósito: são saída
de build. Para gerar, veja o README de cada projeto.

## Documentação

- [docs/](docs/) — notas de build, conferência do pacote e o README original do
  Setup Manager, de julho de 2026

## Licença

MIT — veja [LICENSE.txt](LICENSE.txt). O runtime do opentrack, usado pelo
SinisterHeadTracker, tem licença própria (ver `doc/3rdparty-notices` na
distribuição oficial do opentrack).

## Autor

Sinister Race Team / Rene Oliveira
