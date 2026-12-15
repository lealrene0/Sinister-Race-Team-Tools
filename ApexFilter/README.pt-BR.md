**🇧🇷 Português** · [🇬🇧 English](README.md)

# ApexFilter (Sinister Filter)

Filtro de resposta para volantes de corrida no Windows. Lê o controle pelo
XInput, aplica curvas de resposta e deadzone ajustáveis, e envia o resultado
como um joystick virtual do vJoy — que é o que o jogo enxerga.

Feito para o iRacing, mas funciona com qualquer jogo que aceite DirectInput/XInput.

## Por que existe

Volantes com curso curto (G29, G920, T150) ficam nervosos no centro e lentos
nas pontas. O ApexFilter deixa você desenhar a curva de cada eixo
separadamente — direção, freio e acelerador — e ver o resultado no gráfico
antes de sentir no jogo.

## O que faz

- **Curva por eixo**: direção, freio e acelerador, cada um com expoente próprio
- **Saturação opcional**: corta o topo do curso sem perder resolução no meio
- **Deadzone e suavização (EMA)**: reduz o tremor do stick pequeno
- **Limitador de velocidade de giro**: ms mínimos para ir de centro a batente
- **Preview ao vivo**: o gráfico desenha a mesma função que roda em tempo real,
  com um marcador mostrando onde o volante está agora
- **Modo ativo/pausado**: alterna o filtro sem fechar o app
- **Auto-save com debounce**: mexeu no slider, gravou — sem botão de salvar
- **Reconexão do vJoy**: solta e readquire o dispositivo sem reiniciar
- **Instância única**: um mutex impede duas cópias brigando pelo mesmo idVjoy
- **Bandeja do sistema**: o app minimiza e continua rodando

## Como funciona por dentro

```
Controle físico (XInput)
        ↓  varre os 4 slots, não trava no 0
    AplicarCurva(expoente, deadzone, saturação)
        ↓
    Suavização EMA + limitador de velocidade
        ↓
    vJoy (joystick virtual)
        ↓
      iRacing
```

Os gatilhos (LT/RT) são tratados de forma independente: acelerador e freio
podem estar acionados ao mesmo tempo e nenhum anula o outro.

## Requisitos

- Windows 10/11 x64
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download)
- [vJoy](https://sourceforge.net/projects/vjoystick/) instalado — o app usa
  `vJoyInterfaceWrap.dll` de `C:\Program Files\vJoy\x64\`
- Um volante reconhecido pelo XInput

## Compilar

```bash
dotnet build ApexFilter/ApexFilter.csproj -c Release
```

O instalador é gerado com Inno Setup a partir de `ApexFilter/ApexFilter.iss`
(produto: "Sinister Filter", publisher: Sinister Race Team).

## Configuração

O app grava um JSON com os valores de cada eixo. Config antiga sem os campos
novos (deadzone, suavização, velocidade máxima) cai nos padrões — não quebra.

| Campo | Padrão | O que é |
|---|---|---|
| `CurvaDirecao` | 3.0 | expoente da direção |
| `SatDirecao` | 0.85 | saturação da direção |
| `CurvaFreio` | 2.0 | expoente do freio |
| `CurvaAcel` | 2.0 | expoente do acelerador |
| `Deadzone` | 0.0 | zona morta |
| `Suavizacao` | 0.2 | fator do EMA |
| `VelocidadeMaxMs` | 120 | ms para giro completo; 0 = sem limite |

## Estrutura

```
ApexFilter/
├── ApexFilter.csproj      projeto WinForms, net10.0-windows
├── Program.cs             entrada + mutex de instância única
├── ApexForm.cs            UI, curvas, loop de leitura, vJoy
├── ApexFilter.iss         instalador Inno Setup
├── vJoyInterface.dll      SDK do vJoy
└── Resources/AppIcon/     ícone
```

## Licença

MIT.
