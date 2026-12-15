**🇧🇷 Português** · [🇬🇧 English](README.md)

# MobileDesk — cliente Android

Transforma o celular em teclado, mouse e painel de controle do PC. Feito para
jogar e trabalhar no Windows à distância, na mesma rede Wi-Fi, sem nuvem, sem
conta e sem serviço pago.

Este repositório é só o **cliente Android**. O servidor
(`MobileDesk-Windows-11.exe`) roda no PC e escuta na porta 8765.

## Como funciona

```
Celular (este app)  ──HTTP──►  MobileDesk-Windows-11.exe  (PC, porta 8765)
   │                                    │
   └── /api/pair      pareamento por PIN de 6 dígitos
       /api/input     mouse e teclado
       /api/clipboard área de transferência
       /api/status    estado do PC
```

A comunicação é **HTTP sem criptografia**, pensada para LAN doméstica
confiável. Não encaminhe a porta 8765 para a internet.

## O que o celular faz

**Mouse**
- arrastar no touchpad move o cursor
- toque = clique
- toque longo = arrastar
- dois dedos = scroll
- toque de dois dedos = clique direito
- botões esquerdo / direito / central, duplo clique e hold manual

**Teclado**
- letras, números, pontuação, teclas de navegação, numpad
- Ctrl / Alt / Shift / Win
- F1 a F12 e atalhos do Windows
- combinações (Ctrl+C, Ctrl+V…)
- teclas pressionáveis e soltas — necessário em jogos
- caracteres Unicode e modo Colar

**Área de transferência**
- envia texto do Android para o Windows

**PC**
- abrir terminal, bloquear, desligar, reiniciar, cancelar

## Como gerar o APK

Este repositório contém o **projeto**, não um APK pronto.

1. Instale o Android Studio
2. Abra esta pasta no Android Studio
3. Aguarde a sincronização do Gradle e a instalação do **Android SDK 35**
   (o app usa Android Gradle Plugin 8.7.3 e JDK 17)
4. `Build → Build Bundle(s) / APK(s) → Build APK(s)`
5. O APK de debug sai em
   `app/build/outputs/apk/debug/app-debug.apk`
6. Copie para o celular e instale. Se o Android pedir, autorize a instalação
   apenas para o gerenciador de arquivos escolhido
7. Abra o MobileDesk, digite o IPv4 privado do PC e o PIN de 6 dígitos

### Compilar pelo GitHub Actions

O workflow `.github/workflows/android-apk.yml` compila o APK a cada push ou
execução manual. O artefato fica em **Actions → Artifacts**.

## Requisitos

- Android 8.0 (API 26) ou superior
- Mesma rede Wi-Fi privada que o PC
- `MobileDesk-Windows-11.exe` rodando no PC, porta 8765

## Estrutura

```
android-native/
├── build.gradle
├── settings.gradle
├── gradle.properties
├── app/
│   ├── build.gradle
│   └── src/main/
│       ├── AndroidManifest.xml
│       ├── java/com/mobiledesk/remote/MainActivity.java
│       └── res/                    ícones em todas as densidades
├── .github/workflows/android-apk.yml
├── LEIA-ME-ANDROID.txt             guia original, em português
└── LICENSE.txt                     MIT
```

## Estado de validação — leia isto

O projeto foi preparado em Java/Gradle, mas **o APK não foi gerado nem testado
em um telefone Android** no ambiente onde foi escrito (não havia Android
SDK/Gradle disponíveis). O servidor Windows foi compilado.

Ou seja: o código está completo e o caminho de build está descrito, mas a
primeira compilação de verdade é a sua.

## Limitações conhecidas

- HTTP sem criptografia — só para rede doméstica confiável
- Ctrl+Alt+Del real é protegido pelo Windows e não pode ser simulado
- Jogos com anticheat podem recusar entrada simulada

## Licença

MIT — veja [LICENSE.txt](LICENSE.txt).
