**🇧🇷 Português** · [🇬🇧 English](README.md)

# Compound Intraday

App pessoal, em português, para registrar trades day trade e planejar o
caminho até um objetivo de capital — com contas do mês, compras de equipamento
e uma pausa programada no meio do caminho.

Roda no Android (APK) e na web. Funciona offline, com dados locais, sem
permissão de internet.

## O que ele responde

- Quanto eu tenho de capital operacional hoje?
- Quantos contratos posso operar sem furar a regra?
- Quanto já está comprometido com as contas do mês?
- Quantos acertos faltam para chegar ao objetivo?
- Esse equipamento cabe no plano, ou atrasa o capital?

## As abas

| Aba | O que faz |
|---|---|
| **Carteira** | capital inicial, data-base, visão do dinheiro |
| **Diário** | registro dia a dia: entradas, resultado, saldo do próximo pregão |
| **Contas** | orçamento mês a mês, vencimento, provisão |
| **Jornada** | simulação de 5 a 10 acertos/dia até cruzar o limiar |
| **Objetivos** | seis ritmos × três estratégias para as compras |
| **Livre** | capital operacional, reserva e dinheiro livre |

## As regras, em resumo

Estas são as premissas que o app aplica. Estão aqui porque número escondido em
código não se audita:

- **Margem modelada**: R$ 155 por contrato WIN; ganho líquido R$ 10 por
  contrato a cada acerto de 50 pontos
- **Lote** = máximo(0, piso(capital operacional ÷ 155)), recalculado antes de
  cada operação. A reserva não compõe lote
- **Diferenças** entre "saldo anterior + resultado" e o fechamento declarado
  aparecem como ajuste — nunca viram lucro
- **Fechamentos explicitamente declarados** não são alterados ao editar um dia
  antigo
- **Transferências internas** (separar para contas / devolver ao capital) não
  criam lucro nem despesa
- **Pagar conta** usa a reserva primeiro e o capital só para a diferença
- **Dinheiro livre** = máximo(0, capital operacional − capital protegido −
  contas sem reserva − compras pendentes)
- **Campo vazio ≠ zero**: vazio significa não definido, zero significa sem
  despesa. Nenhum valor é presumido ou repetido
- **Horizonte** de até 260 pregões; Jornada e visão consolidada limitam a 400
  contratos

### Objetivos

Compara seis ritmos em três estratégias:

1. manter pelo menos 3 contratos
2. manter pelo menos 5 contratos
3. equilibrado — preserva pelo menos 5 e 75% do lote anterior à compra

Ordem das compras no plano padrão: G29 R$ 1.300 → GPU R$ 1.500 →
CPU R$ 1.300 → RAM DDR4 3200 R$ 1.700.

### Pausa

Padrão de 15/12/2026 a 15/01/2027, inclusiva. Durante a pausa o app **não
simula operações**, mas mantém aportes e vencimentos. Todas as datas são
ajustáveis.

## Instalar

Instale o APK por cima da versão anterior para preservar o histórico — o pacote
e o certificado são os mesmos. **Faça um backup JSON antes.** Android 7
(API 24) ou posterior, APK universal.

## Rodar a versão web

```bash
npm install
npm start          # servidor local em scripts/serve.mjs
```

## Testes

```bash
npm test           # node --test tests/*.test.mjs
```

## Build

```bash
npm run build:android-web    # gera os arquivos locais do app Android
```

## Requisitos

- Node.js 20+ (para a versão web e os testes)
- Android Studio com SDK 35 e JDK 17 (para o APK)

## Estrutura

```
CompoundIntraday/
├── package.json          scripts: start, test, build:android-web
├── README.md             este arquivo
├── VERIFICACAO.md        checklist de conferência
├── scripts/              serve.mjs, build-native-web.mjs
├── tests/                testes em node:test
├── android-native/       projeto Android nativo (Java)
├── android/              recursos do app
└── dist/                 saída do build (não versionado)
```

## Aviso

Este é um app **pessoal de contabilidade e planejamento**. Ele não é
recomendação de investimento, não prevê mercado e não garante resultado. Todos
os números de simulação são projeções sob as premissas acima.

## Licença

MIT.
