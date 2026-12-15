# Compound Intraday

[🇧🇷 Português](README.pt-BR.md) · **🇬🇧 English**

Personal app, in Portuguese, to log day-trading trades and plan the path to a
capital goal — with monthly bills, equipment purchases and a scheduled pause in
the middle.

Runs on Android (APK) and on the web. Works offline, with local data, no internet
permission.

## The questions it answers

- How much trading capital do I have today?
- How many contracts can I trade without breaking the rule?
- How much is already committed to this month's bills?
- How many winning days are left before the goal?
- Does this piece of equipment fit the plan, or does it delay the capital?

## The tabs

| Tab | What it does |
|---|---|
| **Carteira** (wallet) | starting capital, base date, money overview |
| **Diário** (journal) | day by day: entries, result, next session's balance |
| **Contas** (bills) | month by month budget, due date, provision |
| **Jornada** (journey) | simulation of 5 to 10 winning trades a day to the threshold |
| **Objetivos** (goals) | six paces × three strategies for the purchases |
| **Livre** (free money) | trading capital, reserve and free money |

## The rules, in short

These are the premises the app applies. They are here because a number hidden in
code cannot be audited:

- **Modelled margin**: R$ 155 per WIN contract; net gain R$ 10 per contract on a
  50-point win
- **Lot size** = max(0, floor(trading capital ÷ 155)), recalculated before every
  trade. The reserve does not count towards lot size
- **Differences** between "previous balance + result" and the declared close
  appear as an adjustment — they never become profit
- **Explicitly declared closes** are not changed when you edit an old day
- **Internal transfers** (set aside for bills / return to capital) create no
  profit and no expense
- **Paying a bill** uses the reserve first and the capital only for the
  difference
- **Free money** = max(0, trading capital − protected capital − bills without a
  reserve − pending purchases)
- **Empty field ≠ zero**: empty means undefined, zero means no expense. No value
  is presumed or repeated
- **Horizon** of up to 260 trading days; the journey and consolidated view cap
  at 400 contracts

### Goals

Compares six paces across three strategies:

1. keep at least 3 contracts
2. keep at least 5 contracts
3. balanced — preserves at least 5 and 75% of the lot before the purchase

Default purchase order: G29 R$ 1,300 → GPU R$ 1,500 → CPU R$ 1,300 →
DDR4 3200 RAM R$ 1,700.

### Pause

Default from 15/12/2026 to 15/01/2027, inclusive. During the pause the app
**does not simulate trades**, but keeps deposits and due dates. All dates are
adjustable.

## Install

Install the APK over the previous version to preserve history — the package and
certificate are the same. **Make a JSON backup first.** Android 7 (API 24) or
newer, universal APK.

## Run the web version

```bash
npm install
npm start          # local server from scripts/serve.mjs
```

## Tests

```bash
npm test           # node --test tests/*.test.mjs
```

## Build

```bash
npm run build:android-web    # generates the Android app's local files
```

## Requirements

- Node.js 20+ (for the web version and the tests)
- Android Studio with SDK 35 and JDK 17 (for the APK)

## Structure

```
CompoundIntraday/
├── package.json          scripts: start, test, build:android-web
├── README.md             this file
├── VERIFICACAO.md        verification checklist (Portuguese)
├── scripts/              serve.mjs, build-native-web.mjs
├── tests/                tests with node:test
├── android-native/       native Android project (Java)
├── android/              app resources
└── dist/                 build output (not versioned)
```

## Disclaimer

This is a **personal bookkeeping and planning app**. It is not investment
advice, it does not predict the market and it does not guarantee results. Every
simulation figure is a projection under the premises above.

## License

MIT.
