# Conferência do pacote — o que foi checado

Feito em 14/12/2026, em segundo plano, sem tocar nos projetos originais.

## 1. Cópia

Os originais em `C:\Users\Rene Oliveira\source\repos\` **não foram
alterados**. Todo o trabalho foi feito numa cópia em
`Desktop\cyberpunk2077\_repo_para_github\`.

## 2. O que entrou

Só código-fonte, projeto e recurso. Nenhum binário compilado.

| Projeto | Arquivos |
|---|---|
| ApexFilter | 8 |
| CompoundIntraday | 21 |
| DashSinisterApp | 27 |
| Lastro | 41 |
| MeuDashboardSimRacing | 14 |
| SinisterHeadTracker | 32 |
| SinisterSetupManager | 35 |
| android-native | 19 |
| **raiz** (README, LICENSE, .gitignore, guias) | 4 |
| **total** | **201 arquivos, 2,9 MB** |

Antes eram ~2,5 GB. A diferença é build, `publish/`, `dist/`, `node_modules/`
e o runtime do opentrack.

## 3. Recursos conferidos um por um

Cada `Include=` dos `.csproj` foi testado: o arquivo existe na cópia?

| Projeto | Recurso | |
|---|---|---|
| ApexFilter | `Resources/AppIcon/appicon.ico` | ✅ |
| ApexFilter | `vJoyInterface.dll` | ✅ copiado |
| Lastro | `AppIcon/appicon.svg`, `appiconfg.svg`, `Splash/splash.svg` | ✅ |
| Lastro | `Fonts/OpenSans-*.ttf` (2) | ✅ copiadas |
| Lastro | `Styles/Colors.xaml`, `Styles/Styles.xaml` | ✅ |
| DashSinisterApp | `AppIcon/appicon.jpg` | ✅ (faltava, copiado) |
| DashSinisterApp | `Splash/splash.svg` | ✅ |
| MeuDashboardSimRacing | `Sinister.ico`, `app.manifest` | ✅ |
| SinisterSetupManager | `Assets/Sinister.ico`, `Assets/SinisterLogo.jpg` | ✅ (faltavam, copiados) |
| SinisterHeadTracker | `Assets/Sinister.ico`, `Assets/SinisterLogo.jpg` | ✅ (faltavam, copiados) |

**Três recursos faltavam na primeira cópia** — os `Assets` dos dois projetos
Sinister e o `appicon.jpg` do DashSinisterApp. Já corrigido.

## 4. Correções feitas

| O que | Onde | Por quê |
|---|---|---|
| Caminho do vJoy | `ApexFilter.csproj` | era `..\..\..\..\..\..\Program Files\vJoy\...` (relativo quebrado); virou `$(ProgramFiles)\vJoy\x64\...` |
| Caminho pessoal | `CompoundIntraday/README.md` | citava `C:\Users\Rene Oliveira\...`; trocado por "uma pasta própria" |
| Perfis de publicação | 3 × `FolderProfile.pubxml` | continham caminho absoluto do seu usuário; removidos |
| Pastas vazias | 3 × `Properties/PublishProfiles` | não serviam para nada |

## 5. Segurança

- **Nenhum segredo.** Procurei por `api_key`, `secret`, `password` e chave no
  formato `sk-...`. Os únicos acertos foram `CancellationToken`,
  `getWindowToken` e a tokenização de texto do SetupManager — nada sensível.
- **`.openai/` ficou de fora** de propósito (configuração local).
- **Nenhum `.keystore`, `.jks` ou `.apk`.**
- **Nenhum `db.sqlite3`.**

## 6. Dados pessoais que permaneceram (de propósito)

Estes são seus e aparecem no código, não em configuração:

| Onde | O que |
|---|---|
| `Lastro.csproj` | `ApplicationId` = `com.reneleal.lastro` |
| `Form1.cs` do SetupManager | "Developed by Rene Oliveira \| Sinister Race Team" |
| `README.md` raiz | "Sinister Race Team / Rene Oliveira" |

Se quiser anonimizar, me diga — mas num repositório de autor isso é normal.

## 7. O que NÃO foi testado

**Nada foi compilado.** Não há .NET SDK, Node nem Android SDK nesta máquina,
então não pude rodar `dotnet build`. O que fiz foi verificar que cada arquivo
referenciado existe e que os caminhos estão corretos.

A primeira compilação de verdade será sua. Se der erro, me manda a mensagem.
