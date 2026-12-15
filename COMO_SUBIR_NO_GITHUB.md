# Como subir no GitHub

A pasta `_repo_para_github` já está pronta: código-fonte, README de cada
projeto, `.gitignore`, licença. Só falta empurrar.

**Nada foi enviado.** Isso é seu para decidir.

---

## Antes de tudo: dois ajustes

### 1. Trocar o e-mail pessoal do CompoundIntraday

O `CompoundIntraday/README.md` menciona o caminho
`C:\Users\Rene Oliveira\source\repos\CompoundIntraday`. Se o repositório for
público, isso expõe seu nome de usuário do Windows.

Sugestão: trocar essa linha por
`Projeto isolado em uma pasta própria.`

### 2. Verificar se há segredo nos arquivos

Procurei por chave de API, token e senha. Não achei nada, mas confira você:

- `CompoundIntraday/.openai/` **não foi copiado** (fica de fora de propósito)
- nenhum `.keystore` / `.jks` foi copiado
- `config.json` e `db.sqlite3` de mods não fazem parte disto

---

## Caminho A — GitHub Desktop (mais fácil)

1. Instale o [GitHub Desktop](https://desktop.github.com/)
2. `File → Add local repository` → aponte para `_repo_para_github`
3. Ele avisa que não é um repositório e oferece **create a repository** — aceite
4. Dê um nome (sugestão: `sinister-projects`) e escolha **Private** no começo
5. `Publish repository`

## Caminho B — linha de comando

O `git` **não está instalado** nesta máquina. Instale de
[git-scm.com](https://git-scm.com/download/win) e depois:

```bash
cd "C:\Users\Rene Oliveira\Desktop\cyberpunk2077\_repo_para_github"
git init
git add .
git commit -m "Coleção de projetos Sinister: sim racing, controle e finanças"
git branch -M main
git remote add origin https://github.com/SEU-USUARIO/sinister-projects.git
git push -u origin main
```

## Caminho C — pela web (sem instalar nada)

1. Crie o repositório no github.com
2. Na página vazia, clique em **uploading an existing file**
3. Arraste a pasta inteira
4. Commit

Funciona, mas o `.gitignore` só passa a valer nos próximos envios.

---

## O que foi deixado de fora (e por quê)

| Item | Tamanho | Por quê |
|---|---|---|
| `SinisterHeadTracker/opentrack/install/` | 295 MB | binários de terceiros; baixe do opentrack oficial |
| `SinisterHeadTracker/dist/` | 971 MB | saída de build |
| `SinisterHeadTracker/SinisterHeadTracker/bin+obj` | 335 MB | saída de build |
| `MeuDashboardSimRacing/publish/` e `output/` | 202 MB | saída de build |
| `SinisterSetupManager/publish/` | 203 MB | saída de build |
| `CompoundIntraday/node_modules/` | — | dependências |
| `CompoundIntraday/dist/` | — | saída de build |
| `CompoundIntraday/.openai/` | — | configuração local da ferramenta |

**Resultado:** de ~2,5 GB para **2,9 MB**. É o código, que é o que importa
num repositório.

---

## Estrutura que vai subir

```
sinister-projects/
├── README.md                 visão geral dos 8 projetos
├── LICENSE.txt               MIT
├── .gitignore                cobre .NET, Android, Node
├── COMO_SUBIR_NO_GITHUB.md   este arquivo
├── ApexFilter/
├── SinisterHeadTracker/
├── MeuDashboardSimRacing/
├── DashSinisterApp/
├── SinisterSetupManager/
├── Lastro/
├── CompoundIntraday/
└── android-native/
```

Cada pasta tem seu próprio `README.md` com: o que é, como funciona por dentro,
requisitos, como compilar, estrutura de arquivos e licença.

---

## Depois de subir

- **Privado primeiro.** Você revisa com calma e torna público depois, se quiser
- O workflow `.github/workflows/android-apk.yml` do `android-native` começa a
  compilar o APK sozinho a cada push — de graça, nos servidores do GitHub
- Para o HeadTracker funcionar a partir do repositório, é preciso baixar o
  opentrack separado (o README dele explica onde colocar)
