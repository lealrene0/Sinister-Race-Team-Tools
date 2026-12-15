**🇧🇷 Português** · [🇬🇧 English](README.md)

# Sinister Setup Manager

Organizador de setups do iRacing. Pega a pasta onde você despeja os downloads —
zips, `.sto`, nomes bagunçados — identifica carro e pista de cada um, e
organiza tudo em pastas limpas, com backup e histórico do que foi movido.

## O problema que resolve

Setup baixado do Garage61, do Discord ou do fórum vem como
`bmw_m4_gt3_spa_v3_HOTLAP_final(2).zip`. Depois de 200 arquivos, você não sabe
mais o que é o quê. O Setup Manager lê o nome, o conteúdo do zip e a pasta de
origem, identifica carro e pista, e monta a árvore certa.

## Como funciona

```
Pasta de origem (bagunçada)
        ↓  leitura de nome → zip → pasta (nessa prioridade)
   DetectionEngine (tokens normalizados)
        ↓
   catálogo versionado de carros e pistas
        ↓
   FuzzyMatcher  →  AmbiguityResolver  →  AprendizadoAutomatico
        ↓
Pasta organizada + quarentena _NAO_IDENTIFICADOS
```

## O que faz

- **Motor de detecção por token normalizado** (`DetectionEngine.cs`), que
  resolve abreviações, acentos e variações de nome
- **Catálogo versionado** de carros e pistas, importável da instalação do
  iRacing com um botão ("📥 Catálogo iRacing")
- **Aprendizado automático**: quando você corrige uma identificação, ele lembra
- **Resolução de ambiguidade**: quando dois carros batem, ele pergunta em vez
  de adivinhar
- **Quarentena** `_NAO_IDENTIFICADOS` para o que não deu para identificar
- **Backup automático** antes de mexer em qualquer pasta (`BackupManager`)
- **Histórico de operações**: o que foi movido, de onde, para onde
- **Exportar para Discord** e **exportar não identificados** para revisão
- **Leitor de `.sto`**: abre o setup e lê os metadados de dentro
- Instalador Inno Setup próprio

## Requisitos

- Windows 10/11 x64
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download)
- iRacing instalado (para importar o catálogo)

## Compilar

```bash
dotnet build SinisterSetupManager/SinisterSetupManager.csproj -c Release
```

O `build.cmd` faz o publish; `SinisterSetupManager.iss` gera o instalador.

## Estrutura

```
SinisterSetupManager/
├── SinisterSetupManager.csproj   versão 1.17.0
├── Form1.cs / Designer.cs        janela principal
├── DetectionEngine.cs            motor de detecção por token
├── DetectionCatalog.cs           catálogo versionado
├── DetectionLogger.cs            log do que foi detectado
├── SetupScanner.cs               varredura das pastas
├── SetupOrganizador.cs           move os arquivos
├── SetupItem.cs                  modelo de um setup
├── ArchiveProcessor.cs           lê zip e extrai informações
├── LeitorSetupSto.cs             lê o formato .sto
├── FuzzyMatcher.cs               comparação aproximada
├── NomeVariations.cs             variações de nome
├── NormalizadorPastas.cs         nomes de pasta consistentes
├── AmbiguityResolver.cs          quando dois candidatos empatam
├── AprendizadoAutomatico.cs      memória das correções
├── BackupDetector.cs / BackupManager.cs
├── OperacaoHistorico.cs          histórico de movimentações
├── OrganizacaoPreset.cs          presets de organização
├── ConfiguracaoUsuario.cs        preferências
├── IRacingCalendar.cs            calendário de temporadas
├── ExportadorDiscord.cs          exportação para o Discord
├── ExportadorNaoIdentificados.cs
└── FormCadastroManual.cs         cadastro à mão quando falha
```

## Histórico de correções

Veja [MUDANCAS.md](MUDANCAS.md) — lá está documentada a reescrita do motor de
detecção e as cinco causas do problema de pastas erradas (o famoso
`bmw/circuit/`).

## Licença

MIT.
