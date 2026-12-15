# Sinister Setup Manager — correções de detecção

## Arquivos alterados

| Arquivo | O que mudou |
|---|---|
| `DetectionEngine.cs` | **NOVO** — motor de detecção por token normalizado |
| `DetectionCatalog.cs` | Reescrito: catálogo versionado, merge em vez de substituição, importação da instalação |
| `SetupScanner.cs` | Reescrito: prioridade nome do arquivo → zip → pasta |
| `ArchiveProcessor.cs` | `ExtrairInformacoesNome` agora resolve pelo catálogo |
| `SetupOrganizador.cs` | Quarentena `_NAO_IDENTIFICADOS`; abreviação do Cadillac corrigida |
| `Form1.cs` | Botão “📥 Catálogo iRacing” + handler `BtnImportarCatalogo_Click` |

Nada mais foi tocado. `FuzzyMatcher`, `NomeVariations`, `AprendizadoAutomatico`,
`AmbiguityResolver`, `BackupManager`, `OperacaoHistorico`, presets e o resto da UI
continuam iguais.

---

## As 5 causas do problema

### 1. `ArchiveProcessor` inventava nome de pasta — origem do `bmw/circuit/`

O código antigo pegava **o primeiro token com mais de 2 letras** do nome do .zip como carro:

```csharp
foreach (var parte in partes)
    if (string.IsNullOrEmpty(info.Carro) && parte.Length > 2)
        info.Carro = parte;            // "BMW M4 GT3 ..." -> "BMW"
```

E qualquer palavra contendo Circuit/Speedway/Raceway/Park/Ring como pista:

```csharp
if (parte.Contains("Circuit", ...))
    info.Pista = parte;                // "Circuit de Spa-Francorchamps" -> "Circuit"
```

Pior: o `SetupScanner` **sobrescrevia** a detecção correta do nome do arquivo com isso:

```csharp
if (!string.IsNullOrEmpty(archiveEntry.CarroDetectado))
    item.Carro = archiveEntry.CarroDetectado;   // joga fora o que estava certo
```

Agora o zip resolve pelo catálogo e só entra como **fallback**, nunca por cima.

### 2. `catalog.json` apagava o catálogo do código

```csharp
CarrosMap = new Dictionary<string,string>(catalogSalvo.Carros, ...);  // substituía TUDO
```

Era por isso que adicionar `indianapolis` no código não mudava nada: o `catalog.json`
gravado numa sessão anterior (já contaminado com `bmw`, `circuit`) vencia sempre.

Agora: `CatalogoVersao = 3`. O json guarda só `CarrosUsuario` / `PistasUsuario` e é
mesclado por cima do catálogo do código. Json em formato antigo vira
`catalog.json.v1.bak` e é descartado.

### 3. Aliases errados no catálogo

| Alias | Antes | Agora |
|---|---|---|
| LagunaSeca / Laguna | `limerock` | `lagunaseca` |
| Algarve / Portimao | `mugello` | `algarve` |
| SummitPoint | `summit` | `summitpoint` |
| indy / ims / brickyard | *não existia* | `indianapolis` |

### 4. Matching por `Contains` nos dois sentidos

```csharp
parteUpper.Contains(alias) || alias.Contains(parteUpper)
```

`string.Contains` é case-sensitive por padrão, então o resultado dependia da
capitalização de cada chave. `"GT3".Contains("GT")` casava o Ford GT; `"MustangGT3"`
era pego por qualquer token `GT3`. Aliases de 2 letras (`GT`, `SF`, `C8`, `R8`)
envenenavam a detecção inteira.

### 5. Fuzzy avaliava um candidato por vez

```csharp
FuzzyMatcher.FindBestMatch(parte, new[] { pastaOficial })   // lista de 1 elemento
```

Devolvia o **primeiro** que passasse do limiar 0.6, não o melhor de todos.

---

## Regras do novo motor (`DetectionEngine`)

1. **Alias mais específico vence**, o tipo de casamento só desempata
   (`pontuação = tamanho_do_alias × 10 + peso`). Assim `nurburgring_combined`
   ganha de `nurburgring` e `bmwm4gt3` ganha de `m4`.
2. **Token exato** > **n-grama** (`bmw_m4_gt3` → `bmwm4gt3`) > **substring**
   (só para alias com 6+ caracteres).
3. Alias com menos de 4 caracteres **só** casa como token exato.
4. Lista de palavras genéricas (`circuit`, `speedway`, `park`, `ring`, `gt3`,
   `setup`, `week`, `imsa`…) que nunca viram nome de pasta.
5. Empate entre dois oficiais diferentes = **AMBÍGUO**: fica vazio e vai para o
   cadastro manual, em vez de chutar.
6. Tokens consumidos pelo carro são bloqueados na busca da pista.
7. Fallback por pasta varre **segmento por segmento**, do mais próximo do arquivo
   para o mais distante — não é mais `caminho.Contains("spa")`, que casava com
   qualquer pasta tipo `SpaceSetups`.

---

## Botão “📥 Catálogo iRacing”

Lê `cars\` e `tracks\` da instalação real e registra como oficial toda pasta que
ainda não estiver no catálogo (inclusive aninhadas, tipo `radical\sr8`). Procura
sozinho em `C:\Program Files (x86)\iRacing`, `C:\Program Files\iRacing`,
`D:\iRacing`, `C:\iRacing`; se não achar, abre o seletor de pasta.

Também grava `catalogo_validacao.txt` ao lado do executável:

```
=== PISTAS ===
No catalogo mas NAO instalados (N) - possivel nome errado ou conteudo nao comprado:
   - spielberg
Instalados mas FORA do catalogo (N) - use Importar da Instalacao:
   + redbullring
```

**Rode isso uma vez antes de tudo.** Estes nomes do catálogo estático vieram do meu
conhecimento e não da sua instalação — confira no relatório:
`spielberg`, `twinring`, `nurburgring_combined`, `summitpoint`, `concord`,
`vegas`, `california`, `oran`, `lakeland`.

---

## Quarentena

Arquivo sem carro **ou** sem pista ia para `Path.Combine(destino, "", "")`, que em
.NET simplesmente some com o segmento vazio — o .sto caía solto na raiz de
`Documentos\iRacing\setups`. Agora vai para `_NAO_IDENTIFICADOS\`.

---

## Testes executados

24/24 casos de detecção, incluindo os que falhavam antes. Teste ponta a ponta
(escanear → organizar) gerou:

```
_NAO_IDENTIFICADOS/arquivo_misterioso_sem_nada.sto
bmwlmdh/lemans/HYMO_bmwlmdh_lemans_26S4_CEND.sto          <- veio de dentro de .zip
bmwm4gt3/daytona/HYMO_bmwm4gt3_daytona_26S3_R.sto
ferrari296gt3/indianapolis/HYMO_ferrari296gt3_indianapolis_26S4_CQ.sto
mclaren720sgt3/algarve/HYMO_mclaren720sgt3_algarve_26S4_R.sto
porsche963gtp/lagunaseca/HYMO_porsche963gtp_lagunaseca_26S4_Q.sto
```

O .zip usado no teste chamava
`BMW M Hybrid V8 (IMSA) Circuit des 24 Heures du Mans - E-Sports Setup v2.zip` —
exatamente o padrão que antes produzia `bmw\circuit\`.

Compilação verificada em .NET 8 para tudo que não é UI. `Form1.cs` não pôde ser
compilado aqui (WinForms exige Windows), então a alteração nele foi mínima e
isolada: uma declaração de campo, um bloco de criação do botão e um handler novo.

---

## Ordem sugerida

1. Apagar o `catalog.json` da pasta `bin\Debug\net8.0-windows\` (o novo código já
   descarta sozinho, mas apagar tira qualquer dúvida).
2. Compilar e clicar em **📥 Catálogo iRacing**.
3. Abrir `catalogo_validacao.txt` e me mandar a seção de PISTAS.
4. Escanear os setups da S04W01 sem organizar ainda, e conferir a coluna de destino.
5. Organizar.

---

# Rodada 2 — Exportador de não identificados

## Arquivos novos/alterados

| Arquivo | O que mudou |
|---|---|
| `ExportadorNaoIdentificados.cs` | **NOVO** — monta o pacote em Downloads |
| `DetectionLogger.cs` | Expõe `Entradas` (só isso) |
| `SetupScanner.cs` | Preenche o campo `TermosNaoIdentificados`, que estava sempre vazio |
| `DetectionCatalog.cs` | Registra aliases conflitantes |
| `DetectionEngine.cs` | Alias conflitante agora vira AMBÍGUO |
| `Form1.cs` | Botão “📤 Exportar não identificados”, checkbox, segunda linha na barra |

## O pacote gerado

`Downloads\SinisterSetupManager\NAO_IDENTIFICADOS_aaaa-mm-dd_hhmm\`

| Arquivo | Para quê |
|---|---|
| `LEIA_PRIMEIRO.txt` | Resumo: quantos arquivos, quantos problemas, por tipo |
| `PARA_CORRIGIR.txt` | **O importante** — cada termo desconhecido com lacuna para preencher |
| `nao_identificados.csv` | Uma linha por arquivo, separador `;`, abre no Excel |
| `catalogo_atual.txt` | Os nomes oficiais válidos, para preencher sem errar |
| `relatorio_completo.txt` | O relatório que já existia |
| `arquivos\` | Cópia dos `.sto` problemáticos (desmarcável) |

Basta compactar a pasta e enviar. O botão oferece abrir a pasta no Explorer ao terminar.

## Bug encontrado no caminho

`HYMO_mustang_watkinsglen_26S4_R.sto` estava sendo identificado **em silêncio** como
o Mustang da NASCAR (`stockcars\fordmustang2019`), e não como o `fordmustanggt3`.

Causa: `CarrosMap` é um `Dictionary`, então dois oficiais com o mesmo alias colapsam —
o último cadastrado ganha, sem aviso. Agora o catálogo registra esses conflitos
(`CarrosConflitantes` / `PistasConflitantes`) e o motor marca **AMBÍGUO**: o arquivo
fica sem destino e aparece no pacote com a lista de candidatos, em vez de ser
organizado na pasta errada.

Cadastrar o alias manualmente (ou pelo `PARA_CORRIGIR.txt`) encerra o conflito, porque
a escolha do usuário tem prioridade sobre o catálogo padrão.

## Testes

Regressão dos 24 casos: **24/24**. Teste do exportador com 7 arquivos (3 sem nada,
1 sem pista, 1 ambíguo, 2 corretos) gerou os 6 arquivos e copiou os 5 `.sto`
problemáticos.

---

# Rodada 3 — correções vindas do relatório real (119 arquivos)

Os 119 não identificados vinham de **5 termos**:

| Termo | Ocorrências | Resolvido como |
|---|---|---|
| `Majors24` | 42 | **pendente** — precisa da resposta do Rene |
| `SpaGP` | 21 | `spa` |
| `N24` | 16 | `nurburgring_combined` |
| `cadillacvseriesgtp` | 9 | nome oficial corrigido |
| `Spa24h` | 4 | `spa` |

Mais 27 arquivos que não tinham **nenhum** token de pista no nome
(`HYMO_ferrari296gt3_26S3_CEND.sto` e similares).

## Cadillac

O catálogo herdado dizia `cadillacvseriesrgtp`, mas tanto a HYMO quanto a pasta que
já existe em `Documents\iRacing\setups\` escrevem `cadillacvseriesgtp`, sem o "r".
O oficial passou a ser `cadillacvseriesgtp` e a grafia com "r" virou alias — as duas
caem na mesma pasta. **Confirmar no `catalogo_validacao.txt`.**

## Leitura do conteúdo do .sto (`LeitorSetupSto.cs`)

Para os 27 sem pista no nome, o programa agora abre o `.sto` como último recurso.
Lê os primeiros 64 KB, extrai as sequências de texto imprimível e joga no motor.
Não depende do formato exato do arquivo: se o nome da pista estiver escrito lá em
algum lugar, acha; se não estiver, não acha nada e o arquivo vai para o cadastro
manual — não chuta.

Regra mais rígida que a do nome: só aceita alias com 5+ caracteres casado como token
exato ou n-grama. Substring e alias curto são recusados, senão qualquer lixo binário
casaria. A origem fica registrada no log (`pista via conteudo`), dá para auditar.

Desligável por `scanner.LerConteudoSto = false`.

## Tokenizer

`=`, `:`, `;`, `|`, `"`, `<`, `>`, `*`, `?`, `%`, `$` e tab entraram como separadores.
Sem isso, `Track=watkinsglen` virava o token único `trackwatkinsglen` e não casava.

## Testes

10/10 nos casos reais do relatório, regressão 24/24 mantida, e o teste do leitor de
`.sto` confirma os dois lados: acha a pista quando ela está no cabeçalho, e continua
sem destino quando o arquivo é só binário.

---

# Rodada 4 — dois defeitos no próprio exportador

O pacote real (2875 arquivos, 2756 identificados = 95,9%) expôs duas falhas no
`ExportadorNaoIdentificados`:

## 1. Frequência errada no PARA_CORRIGIR.txt

Dizia "majors24 aparece em **5** arquivo(s)" quando aparecia em **42**. Eu estava
contando o tamanho da lista de exemplos, que é limitada a 5, em vez de contar as
ocorrências de verdade. O `relatorio_completo.txt` sempre teve o número certo, o que
tornava os dois arquivos contraditórios.

Agora contagem e exemplos são coisas separadas (`OcorrenciaTermo`).

## 2. Vinte e sete arquivos invisíveis

Arquivos como `HYMO_ferrari296gt3_26S3_CEND.sto` não têm **nenhum** termo
desconhecido — o nome simplesmente não diz a pista. Eles não caíam na seção de
termos (não há termo) nem na de "sem nenhuma pista de identificação" (essa só pegava
`SEM_CARRO_E_PISTA`, e estes são `SEM_PISTA`). Resultado: 27 arquivos não apareciam
em lugar nenhum do `PARA_CORRIGIR.txt`.

Nova seção **SEM INFORMACAO NO NOME**, agrupada por carro + pasta, com lacunas para
preencher.

## 3. Novo: amostra_conteudo_sto.txt

O pacote agora inclui o texto legível de dentro de até 6 `.sto` problemáticos (um por
grupo distinto, 900 caracteres cada). É o cabeçalho técnico do setup, sem dado
pessoal. Responde de uma vez se o `.sto` guarda o nome da pista — e portanto se dá
para resolver sozinho os setups cujo nome não diz nada.

## Testes

Réplica do cenário real (9 sem informação no nome, 12 com `Majors24`, 2 com a pista
só dentro do arquivo): contagem correta (12, não 5), seção nova listando os 9, e os
2 com `Track=monza` no cabeçalho foram identificados pela leitura de conteúdo.

---

# Rodada 5 — o .sto não guarda a pista

Os aliases da rodada 3 funcionaram: **119 → 69 problemas**. `SpaGP`, `Spa24h`, `N24` e
o Cadillac saíram todos.

## A leitura de conteúdo foi desligada

O `amostra_conteudo_sto.txt` dos arquivos reais mostrou que o `.sto` da iRacing é
comprimido/cifrado de ponta a ponta. Não existe cabeçalho legível — arquivos de 2 KB
a 18 KB renderam ~100 caracteres de ruído cada, e as únicas sequências de letras
encontradas foram `GYnJa`, `nMlJe`, `hhiCug`.

Isso não é só inútil, é **perigoso**: ruído aleatório pode casar por acidente com um
nome de pista de 5+ letras e produzir uma detecção errada e silenciosa. Com ~2900
arquivos, a chance de pelo menos um falso positivo não é desprezível.

`LerConteudoSto` agora nasce `false`. O código fica no projeto porque outras lojas
podem exportar `.sto` com cabeçalho em texto — mas para a HYMO não serve.

## Setups sem pista: nova opção

`OrganizacaoPreset.SemPistaNaRaizDoCarro` (padrão **true**).

Os 27 arquivos sem pista no nome não são lixo — são setups válidos cujo nome
simplesmente não diz a pista. Como o iRacing lê setups de qualquer subpasta da pasta
do carro, **inclusive da raiz**, deixá-los em `ferrari296gt3\` é correto e não perde
nada:

```
ferrari296gt3\HYMO_ferrari296gt3_26S3_CEND.sto     <- sem pista, fica na raiz
ferrari296gt3\spa\HYMO_ferrari296gt3_spa_26S3_R.sto
```

Com a opção em `false`, voltam para `_NAO_IDENTIFICADOS\`. Sem carro identificado,
vai para a quarentena de qualquer jeito.

## Pendências

- `Majors24` (42 arquivos) — continua sem resposta possível pelo programa.
- `catalogo_validacao.txt` — confirmar a grafia da pasta do Cadillac.

---

# Rodada 6 — catálogo conferido contra a instalação real

As duas capturas das pastas `cars\` e `tracks\` viraram a fonte da verdade.
Catálogo agora: **133 carros, 121 pistas**, com **zero** nomes de carro divergentes.

## Erros meus, corrigidos

| Era | Virou | Como eu errei |
|---|---|---|
| `cadillacvseriesgtp` | `cadillacvseriesrgtp` | Inverti na rodada 3 confiando na grafia da HYMO. A pasta real **tem** o "r" |
| `summitpoint` | `summit` | O catálogo original estava certo e eu "corrigi" para pior na rodada 1 |
| `concord` | `concordhalf` | Chute meu |
| `detroit` | `belleisle` | A pasta é `belleisle` |
| `radical\radicalsr10` | `radicalsr10` | É pasta de primeiro nível, não subpasta |
| `toyotasupra` | removido | Não existe |
| `nashville` = Superspeedway | `nashville` (Fairgrounds) + `nashvilless` (Superspeedway) | São duas pistas diferentes |

A grafia da HYMO (`cadillacvseriesgtp`) continua como alias, então os 9 arquivos
seguem sendo reconhecidos — só que agora vão para a pasta que o iRacing lê.

## Confirmados pela instalação

`spielberg`, `twinring`, `vegas`, `california`, `oran`, `lakeland` — todos os nomes
que eu tinha marcado como incertos estão certos.

## Adicionados

Carros: 36 que existiam na instalação e faltavam (`amvalkyriegtp`, `ferrari488gt3`,
`porsche911rgt3`, `porsche992cup`, `mercedesamggt3`, `stockcars2`,
`superformulalights324`, a família `dirt*`, entre outros).

Pistas: `irp` (Lucas Oil Raceway), `belleisle`, `nashvilless`, `summit`, `concordhalf`.

Aliases que passariam a colidir com pastas reais foram desfeitos: `488gt3` agora é o
`ferrari488gt3` (não o EVO), `992cup` é o `porsche992cup` (não o 992.2),
`amggt3`/`mercedesgt3` são o `mercedesamggt3` (não o EVO).

## Cuidado ao ler a validação

Ausência na instalação **não** prova nome errado — o iRacing só baixa conteúdo
comprado. As 24 pistas do catálogo que não aparecem (`lagunaseca`, `paulricard`,
`portland`, `sugo`...) são quase certamente conteúdo não comprado, não erro de nome.

A exceção a checar: **`nurburgring_combined`**. Não está na instalação, mas existem
16 setups de N24 organizados para lá. Se a Nordschleife estiver comprada, o nome está
errado; se os setups forem só do pacote semanal da HYMO, está tudo certo.

---

# Rodada 7 — padronizador de pastas antigas

`NormalizadorPastas.cs` (NOVO) + botão **🧹 Padronizar pastas**.

A árvore acumulou dois padrões: pastas antigas com nome de exibição (`WGI`, `VIR`,
`SummitPoint`, `StPete`, `Spa24h`, `Zandvoort`) convivendo com as oficiais em
minúsculo. O organizador só cria pastas novas — nunca arrumava as que já estavam lá.

Cada pasta existente passa pelo catálogo e vai para o nome oficial:

| Situação | Ação |
|---|---|
| `WGI`, destino não existe | renomeia para `watkinsglen` |
| `Zandvoort` vs `zandvoort` | só a caixa difere — no Windows é a **mesma pasta**, então renomeia em duas etapas por um nome temporário |
| `Spa24h` e `spa` existem | mescla: move o conteúdo e remove a origem, se ficar vazia |
| `MinhasCoisas` | não reconhecida — **não é tocada** |

## Segurança

- `Analisar()` não escreve nada. Quem mexe em disco é `Executar()`, e o botão mostra a
  prévia do que vai acontecer antes de pedir confirmação.
- Nada é apagado. A pasta de origem só desaparece se ficar vazia depois da mesclagem.
- Arquivo homônimo no destino **nunca** é sobrescrito: ganha sufixo `__1`, `__2`.
- Pastas que o catálogo não reconhece ficam intactas, por definição.
- Pistas são processadas antes dos carros — renomear a pasta do carro primeiro
  invalidaria os caminhos das subpastas.
- Carro aninhado (`radical\sr8`) é detectado e a subpasta não é confundida com pista.

O relatório vai para `Downloads\SinisterSetupManager\padronizacao_<data>.txt`.

## Teste

Réplica da árvore do `fordmustanggt3`: 5 renomeações, 2 ajustes de caixa, 1 mesclagem
com colisão de nome de arquivo (resolvida com sufixo, sem perder nada), 1 pasta
desconhecida preservada. Regressão 24/24.

---

# Rodada 8 — o bug que apagava setup, e limpeza de pastas vazias

## O bug: mover apagava o arquivo

```csharp
if (File.Exists(caminhoDestino))
    File.Delete(caminhoDestino);        // se destino == origem, apaga o ORIGINAL
File.Copy(item.CaminhoOriginal, caminhoDestino);   // explode: origem nao existe mais
```

Quando o setup **já estava no lugar certo com o nome certo**, origem e destino eram o
mesmo caminho. O código apagava o "destino" — que era o próprio arquivo — e a cópia
falhava em seguida. Resultado: o setup sumia, e como a exceção era só um
`Console.WriteLine`, nada aparecia na tela.

Faltava a outra metade para reproduzir: no modo **"mesma pasta"** o destino era
montado a partir da pasta *do arquivo*, não da raiz escaneada:

```csharp
1 => Path.GetDirectoryName(item.CaminhoOriginal)
```

Isso causava dois estragos. Primeiro, a árvore aninhava a cada execução:
`bmwm4gt3\daytona\bmwm4gt3\daytona\...`. Segundo, origem e destino nunca coincidiam
para serem detectados — até a árvore ficar organizada, e aí o `File.Delete` acertava
o arquivo real. Agora o modo 1 usa `pastaDestinoBase`, que o Form1 já passava.

## A nova regra de movimentação

| Situação | Antes | Agora |
|---|---|---|
| Já está no lugar | apagava o arquivo | não faz nada, conta como "já no lugar" |
| Mesmo nome, conteúdo diferente | sobrescrevia | grava como `nome__1.sto`, os dois sobrevivem |
| Duplicata byte a byte | sobrescrevia | mantém uma, remove a origem só em modo mover |
| Falha na cópia | origem já apagada | origem **sempre** preservada |

A origem só é apagada depois da cópia existir no destino, e a exceção passou a contar
no resultado em vez de sumir no console.

`SetupOrganizador.Resultado` traz movidos, copiados, já no lugar, duplicatas,
renomeados por conflito e erros — tudo mostrado ao final da organização.

## Pastas vazias

Caixa **"apagar pastas vazias ao final"** (ligada por padrão), usada em dois lugares:
depois de padronizar e depois de organizar em modo mover.

`NormalizadorPastas.RemoverPastasVazias` varre das pastas mais profundas para as mais
rasas, então uma pasta que só continha pastas vazias também sai. Só remove diretório
sem **nenhum** arquivo abaixo dele, de qualquer extensão. A raiz nunca é removida.

## Testes

Quatro cenários no mesmo escaneamento: arquivo já no lugar (preservado), arquivo
solto (movido), mesmo nome com conteúdo diferente (virou `__1`, os dois intactos) e
duplicata exata (uma cópia só). Limpeza removeu 2 pastas vazias sem encostar nos
setups. Regressão 24/24.

---

# Rodada 9 — a convenção da VRS

O escaneamento de `Documents\iRacing` inteiro (19497 arquivos, 1652 com problema)
trouxe uma população nova: setups da **VRS**, com convenção completamente diferente
da HYMO.

Rodando os 1652 nomes reais contra o catálogo novo: **1000 resolvidos (60,5%)** e
**zero ambiguidades**.

## As três ambiguidades reais, resolvidas

O sistema de ambiguidade funcionou como projetado — em vez de organizar errado em
silêncio, marcou 201 arquivos:

| Conflito | Arquivos | Decisão |
|---|---|---|
| `MercGT3` → `mercedesamggt3` ou `mercedesamgevogt3` | 144 | apelidos curtos vão para o **EVO** (é o carro das séries GT3 atuais); o de 2016 fica só com o próprio nome |
| `Mustang` → NASCAR ou GT3 | 27 | nos pacotes de loja é sempre o **GT3**; o da NASCAR ganhou `nascarmustang`, `cupmustang` |
| `Sprint` → `chevyvettez06rgt3` ou o sprint car | 30 | "Sprint" em nome de setup é formato de corrida, virou palavra genérica; o carro ficou com `sprintcar` |

## Códigos de temporada da VRS

`26S2PG`, `26S2MS`, `26S2SS`, `26S2RB`, `26S2LK`, `26S2YH`, `26S2JD`, `26S2JF` — as
duas letras finais são o código da série. A regex de season passou a aceitá-las
(`^(\d{2,4})s([1-4])([a-z]{1,3})?$`) e o mesmo padrão foi sincronizado em
`EhTokenDeSeason`, que estava com a regex antiga e por isso ainda listava `26s2lk`
como termo desconhecido.

## Variantes de setup

`Safe`, `Full`, `Wet`, `RWet`, `eWET`, `Loose`, `Tight`, `Stable`, `Trimmed`,
`withOutlap`, `withoutOutlap`, `Sprint`, `Q1`, `R1` entraram na lista de genéricos.
Combustível, duração e voltas viraram regra (`EhTokenDeVariante`): `110L`, `30m`,
`1lap`, `v1`, `v2b`.

## Apelidos novos

Carros: `mgt3`, `merc`, `mercgt3`, `amgt3` → AMG EVO · `fgt3` → Ferrari 296 ·
`fmgt3` → Mustang GT3 · `720gt3` → McLaren · `992gt3r` → Porsche 992 R ·
`pc992`/`pc9922` → Porsche Cup 992.2 · `caddygtp`/`cvr` → Cadillac ·
`sfl` → Super Formula Lights · `ngcup` → NASCAR Next Gen.

Pistas: `nords`, `nords24`, `nordslong`, `nec`, `necw1`..`necw8` → Nordschleife ·
`mexico` → mexicocity · `cotawest`/`cotaeast` → cota.

Lojas reconhecidas: **TCSP**, SRT, CoachDave.

## N-grama a partir de 3 caracteres

`HYMO_IMSA_26S3_CV.R_LeMans_CQ` não era reconhecido porque o ponto separa `CV.R` em
`cv` + `r`, e o n-grama só valia para alias de 4+. Baixou para 3. Regressão 24/24 e
os 21 casos novos passam.

## Pastas temporárias

Cada `.zip` processado criava uma pasta GUID em
`%Temp%\SinisterSetupManager_Extract` que **nunca** era apagada. O relatório mostrou
mais de 600 arquivos vindos de cinco dessas pastas acumuladas. Agora, ao iniciar, as
extrações com mais de 6 horas são removidas.

## O que sobrou

| Termo | Arquivos | Situação |
|---|---|---|
| `Majors24` | 232 | continua sem resposta possível pelo programa |
| `ClassA` / `Bopen` / `Copen` | 30 | classes de oval da VRS, sem carro no nome |

Os 179 "sem carro" restantes são arquivos como `HYMO_bristol_R` e `HYMO_GT_algarve_R`,
que não têm carro no nome. Na simulação eu usei só o nome do arquivo; no programa a
dica do `.zip` de origem deve resolver boa parte deles.

---

# Rodada 10 — sem loja, o nome vira carro_pista

## A loja deixou de ser inventada

`DetectarLoja` devolvia `"HYMO"` quando não achava loja nenhuma no nome. Todo setup
sem loja saía carimbado como HYMO — informação falsa gravada no nome do arquivo.

Agora devolve vazio, e o novo nome é montado só com o que é real:

| Original | Vira |
|---|---|
| `HYMO_bmwm4gt3_spa_26S3_CR.sto` | `HYMO_bmwm4gt3_spa_26S3_CR.sto` |
| `VRS_26S2PG_MGT3_Algarve_Q1_Safe.sto` | `VRS_mercedesamgevogt3_algarve_26S2_R.sto` |
| `meu_favorito_v3.sto` | `bmwm4gt3_watkinsglen_26S3_R_favorito.sto` |
| `setup rapido chuva.sto` | `bmwm4gt3_watkinsglen_26S3_R_rapido-chuva.sto` |

`GerarNomeHYMO` também parou de carimbar `preset.LojaPadrao` em arquivo que não tem
loja — usa a loja que veio no nome, ou nenhuma.

## O resto do nome original é preservado

Sem isso, os dois arquivos da pasta `bmwm4gt3\WGI` do exemplo acima virariam ambos
`bmwm4gt3_watkinsglen_26S3_R.sto`. Um ganharia sufixo `__1` na hora de mover e a
única coisa que os distinguia — "chuva" contra "favorito" — sumiria.

Então os termos não reconhecidos entram no fim do nome (até 3 termos, 30 caracteres).
Quando o nome já é totalmente reconhecido, como nos da HYMO e da VRS, não sobra termo
nenhum e nada é acrescentado.

Efeito colateral bom: `HYMO_Majors24_MercGT3_RWet.sto` vira
`HYMO_mercedesamgevogt3_26S3_RWET_majors24.sto` — a informação do evento fica
guardada no nome mesmo sem sabermos que pista é.

Regressões: 24/24 e 21/21.

---

# Rodada 11 — o acúmulo de `__N`

O relatório de 29027 arquivos trouxe 138 com sufixo `__1`, `__2`, chegando a `__7` —
sete cópias de `HYMO_mclaren720sgt3_26S3_CQ.sto`.

## A causa

O sufixo de conflito era um **contador**, e a verificação de duplicata só olhava o
nome principal. Então, a cada organização:

1. `HYMO_..._CQ.sto` existe, conteúdo diferente → cria `__1`
2. Próxima execução: compara com `HYMO_..._CQ.sto`, diferente de novo → cria `__2`
3. Ninguém nunca comparava com o `__1`, que era idêntico

Organizar duas vezes multiplicava os arquivos.

## A correção

O sufixo passou a ser o **hash do conteúdo** (6 caracteres), não um contador:

```
HYMO_mclaren720sgt3_26S3_CQ.sto          (semana 1)
HYMO_mclaren720sgt3_26S3_CQ_0dd65b.sto   (semana 2)
HYMO_mclaren720sgt3_26S3_CQ_7e3727.sto   (semana 3)
```

O mesmo conteúdo gera sempre o mesmo nome, então a segunda execução reconhece o
arquivo como duplicata em vez de criar mais um. Testado com três passadas seguidas:
3 arquivos no destino, 3 arquivos depois da terceira passada. Antes eram 3, 6, 9.

## Limpeza do que já existe

Caixa **"remover duplicatas exatas"** (desligada por padrão), no fluxo do Padronizar.
Agrupa os `.sto` por SHA256 e, de cada grupo com conteúdo byte a byte idêntico,
mantém um — o de nome mais curto, que costuma ser o original sem sufixo.

Mostra quantos e quantos KB antes de apagar, e pede confirmação separada. É a única
função do programa que apaga arquivo por conteúdo, por isso nasce desligada.

## Situação dos seus 2564

Rodando os nomes reais contra o código atual: **1519 resolvidos (59,2%)**, zero
ambiguidades. Sobram `majors24` (323) e as classes de oval da VRS — `classa` (25),
`bopen` (15), `copen` (10).

---

# Rodada 12 — setup sem loja mantém o nome original

Revertida a renomeação completa dos arquivos sem loja. O nome que o usuário deu é
dele e não pode ser jogado fora — só ganha carro e pista no fim, em forma legível.

| Original | Pasta | Vira |
|---|---|---|
| `meu_favorito_v3.sto` | `fordmustanggt3\daytona` | `meu_favorito_v3 Mustang Daytona.sto` |
| `setup rapido chuva.sto` | `fordmustanggt3\daytona` | `setup rapido chuva Mustang Daytona.sto` |
| `teste_qualy.sto` | `bmwm4gt3\spa` | `teste_qualy M4GT3 Spa.sto` |
| `backup antigo.sto` | `ferrari296gt3` | `backup antigo FerrariGT3.sto` |
| `meu setup n24.sto` | `porsche718gt4\nurburgring_combined` | `meu setup n24 porsche718gt4 Nurburgring Combined.sto` |

Arquivo **com** loja continua no formato `LOJA_carro_pista_season_tipo`, sem mudança.

## Não repete o que o nome já diz

`daytona_race.sto` na pasta `fordmustanggt3\daytona` vira `daytona_race Mustang.sto` —
a pista não entra de novo. A checagem compara os tokens normalizados do nome original
com o nome oficial e com a abreviação.

## Detalhes

- Carro usa a abreviação legível (`fordmustanggt3` → `Mustang`, `bmwm4gt3` → `M4GT3`).
  Sem abreviação cadastrada, cai no nome oficial.
- Pista vira Título com espaços: `nurburgring_combined` → `Nurburgring Combined`.
- Caracteres inválidos de nome de arquivo viram `-`, espaços duplos são colapsados.
- `ObterAbreviacaoCarro` passou a `public static` e teve a chave do Cadillac corrigida
  para `cadillacvseriesrgtp`, que tinha ficado desatualizada desde a rodada 6.

Regressões: 24/24 e 21/21.

---

# Rodada 13 — o prefixo "[ZIP] " virou nome de arquivo

**5453 arquivos, 226 com problema (4,1%).** Os aliases da VRS e da HYMO resolveram
praticamente tudo: sobraram 4 termos (`classa`, `bopen`, `copen`, `majors24`).

## O bug

No `_NAO_IDENTIFICADOS` existem arquivos chamados literalmente
`[ZIP] HYMO_R.sto`, `[ZIP] HYMO_bristol_R.sto`.

O `"[ZIP] "` é um rótulo que o scanner põe em `item.NomeArquivo` só para a grade
mostrar de onde o setup veio. Mas o organizador usava esse mesmo campo para montar o
caminho da quarentena:

```csharp
return Path.Combine(destinoBase, "_NAO_IDENTIFICADOS", item.NomeArquivo);
```

Então o rótulo entrou no nome real do arquivo em disco. Agora o caminho vem sempre de
`Path.GetFileName(item.CaminhoOriginal)`, e o campo ficou documentado como rótulo de
exibição, proibido em caminho.

Considerei separar em duas propriedades, mas a grade gera as colunas automaticamente
a partir de `SetupItem` — propriedade nova viraria coluna nova na tela. Ficou só a
correção no organizador.

## Limpeza do que já foi gravado

`NormalizadorPastas.CorrigirPrefixosDeRotulo` roda junto com o Padronizar e devolve
esses arquivos ao nome certo. Se já existir um com o nome limpo, o conteúdo decide:
diferente ganha sufixo de hash, idêntico fica como está. Nunca sobrescreve.

## O que sobra de verdade

| Termo | Arquivos | O que é |
|---|---|---|
| `classa` | 5 | classe de oval da VRS (Bristol, Kansas, Talladega) |
| `bopen` | 3 | idem |
| `copen` | 2 | idem |
| `majors24` | 1 | o de sempre |

Os outros 211 são setups cujo nome não tem pista (vão para a raiz da pasta do carro)
ou arquivos que já estavam na quarentena sem carro no nome — `HYMO_GT_Nords_1LAP`,
`HYMO_okayama_CQ`. Esses vieram de `.zip` e perderam o contexto quando foram movidos
para a quarentena numa execução anterior; não há de onde recuperar o carro.

---

# Rodada 14 — botão Apagar selecionados

Botão **🗑️ Apagar selecionados** na segunda linha da barra, ao lado do Padronizar.
Apaga do disco os arquivos das linhas marcadas na grade.

## Proteções

Apagar arquivo é a operação mais perigosa do programa, então:

1. **Backup compactado antes.** Usa o `BackupManager` que já existia. Se o backup
   falhar, pergunta se quer apagar mesmo assim — e o padrão da pergunta é "não".
2. **Prévia com contagem e tamanho.** Lista até 15 nomes antes de confirmar.
3. **Confirmação com botão padrão em "Não"** — Enter distraído não apaga nada.
4. **Ignora o que não existe mais**, em vez de acusar erro.
5. **Erro por arquivo não interrompe os outros** e aparece no resumo final.
6. A grade é atualizada na hora, tirando as linhas apagadas.

O caminho vem sempre de `CaminhoOriginal`, nunca do rótulo da grade — a lição da
rodada 13.

---

# Rodada 15 — banco de dados real da HYMO (11.184 setups)

O arquivo trazia o inventário completo da distribuição da HYMO, com caminho inteiro
de cada setup — inclusive o nome de exibição real de cada pista, sem abreviação.
É o dado mais rico que recebi até aqui: 39 carros, 74 pastas de pista distintas.

## Validação com prova, não só "resolveu"

Nas rodadas anteriores eu só conferia se carro e pista foram encontrados. Desta vez
fiz uma checagem mais forte: para as 11.184 linhas, comparei o carro **detectado**
contra o carro da **pasta real** onde o arquivo estava. Isso expõe falso positivo
que "resolveu, mas errado" nunca apareceria de outro jeito.

**Resultado final: 11.184/11.184 resolvidos, zero divergências carro-vs-pasta.**

## Majors24 resolvido — era Le Mans

48 arquivos de `Majors24`, 100% deles dentro da pasta real
`Circuit des 24 Heures du Mans`. Pendência fechada desde a rodada 3.

## Três pistas novas, confirmadas por volume real

`hungaroring` (14 setups), `sachsenring` (58) e `thebend` (100, The Bend Motorsport
Park) não existiam no catálogo.

## Três falsos positivos que só apareceram com a checagem cruzada

A checagem "resolveu" sozinha não pegava isso — o carro saía errado em silêncio:

| Alias | Ia para | Devia poder ir para | Correção |
|---|---|---|---|
| `C8R` | c8rvettegte sempre | chevyvettez06rgt3 também (mesmo código de chassi C8) | virou ambíguo, decide pela pasta |
| `honda` | só o Super Formula Honda | Honda Civic Type R também (Rene tem arquivos assim) | virou ambíguo |
| `PCUP` | só o 992.2 Cup | 992 Cup também (a HYMO não distingue geração no nome) | virou ambíguo |
| `SF` | Toyota sempre (catálogo original, nunca conferido) | Honda também, quando o arquivo não diz o motor | virou ambíguo |

Com o alias virando ambíguo, a detecção por nome fica indefinida e o **fallback de
pasta** resolve certo — foi assim que os 4 casos continuaram 100% corretos depois da
mudança, só que agora sem risco de errar quando não houver pasta para confirmar.

## Correção de nome: NASCAR Mustang é 2022, não 2019

O dado real (arquivos datados de 2026) mostra a pasta como `fordmustang2022`. Meu
catálogo, desde a rodada 6, tinha `fordmustang2019` — nome que eu nunca confirmei
contra a instalação, só herdei do código original. Oficial atualizado; `2019` e
`2022` ficam os dois como alias, então nada que já funcionava quebra.

Sem essa correção, `fordmustang2022` não batia em nenhum alias e caía por
substring genérico em `mustang` — classificando um carro de oval como o GT3 de
circuito. É o mesmo tipo de falha do C8R/honda/PCUP acima, só que descoberta pela
checagem cruzada de pasta, não por termo desconhecido.

## Ruído de log reduzido

`wend`, `qwet`, `wetr`, `wetq`, `rwet`, `ewet`, `cwet` e variantes — bem comuns no
banco real — agora são reconhecidos como palavra de tipo de setup, então param de
aparecer como "termo não identificado" em arquivos que já estavam 100% resolvidos.

## O que sobrou, sem ação necessária

Termos como `nurbgp`, `dtm`, `bathurst12`, `suzuka1000`, `ratl` são apelidos de
evento da HYMO (como o Majors24 era) em arquivos que **já resolvem certo** pela
pasta — não bloqueiam nada, só sobram como texto residual no log. Não vale a pena
enumerar cada um.

Regressões: 24/24, 21/21, e a bateria nova de 11.184 casos reais com verificação
cruzada de pasta.

---

# Rodada 16 — exportar seasons/semanas selecionadas

O painel "3. LIMPEZA DE SEASONS" já existia no código original (herdado, eu nunca
tinha mexido nele). Ele só apagava; agora também exporta, e ficou mais preciso.

## Semana virou um dado próprio

O Track Titan guarda a semana como **pasta** (`Season 2\Week 1\`), não no nome do
arquivo — diferente da HYMO direto, que às vezes usa o formato combinado `S04W01`.
`SetupItem.Semana` (novo) captura isso pela árvore de pastas, do segmento mais
próximo do arquivo para o mais distante, aceitando `Week`, `Semana` ou `W` seguido
de número. Quando o `Season` já vem no formato combinado (`S04W01`), a busca de
pasta nem roda — não duplica.

`SeasonSemanaChave` junta os dois num rótulo só: `"25S2 W01"`, `"26S4 W03"`, ou
apenas `"S04W01"` quando já vem combinado. É essa chave que aparece na lista do
detector e que as duas ações (apagar/exportar) usam para filtrar.

## Apagar ficou mais preciso de brinde

A implementação antiga fazia `Directory.GetDirectories(pasta, "*season*")` e
apagava a árvore inteira que desse match — um wildcard perigoso, e que nem
funcionaria contra a estrutura do Track Titan (season e semana são pastas
separadas, nenhuma se chama literalmente "25S2"). Reescrevi para filtrar os
próprios itens já escaneados pela chave season/semana e apagar **arquivo por
arquivo**, com backup automático antes — mesmo padrão de segurança do "Apagar
selecionados" da rodada 14.

## Exportar (novo)

Fluxo: escaneia a pasta bagunçada do Track Titan → clica "1. Listar" → marca as
combinações de season/semana que quer → clica "3. Exportar Selecionadas" → escolhe
a pasta destino (sugere `Documents\iRacing\setups` por padrão) → confirma.

Copia — nunca move, nunca apaga a origem — para:

```
destino\carro_oficial\pista_oficial\NomeOficial.sto
```

Sem pasta de loja, sem pasta de season, sem "Track Titan" no meio — a estrutura
plana que você pediu. O nome do arquivo reaproveita o que o scanner já calcula
(`item.NovoNome`), então segue o padrão `LOJA_carro_pista_season_tipo` quando há
loja, e as mesmas proteções contra sobrescrita das rodadas 8 e 11: idêntico byte a
byte é pulado, nome igual com conteúdo diferente ganha sufixo de hash.

Setup sem carro ou sem pista identificado fica de fora automaticamente e entra na
contagem final ("N ficaram de fora — corrija antes pelo Corrigir Selecionados").

## Teste

Árvore fiel ao Track Titan (`acuraarx06gtp\Track Titan\2025\Season 2\Week 1\Sebring
International Raceway...`) com 5 arquivos em 3 combinações de season/semana
distintas. Marcando duas delas, exportou exatamente os 4 arquivos esperados para
`carro\pista\arquivo.sto`, ignorando a terceira combinação. A pasta de origem
Track Titan continuou com os 9 arquivos intactos depois — confirma que é cópia,
não movimentação.

Regressão dos 24 casos: mantida.

---

# Rodada 17 — Track Titan, backups, duplicatas, pastas vazias e pacote para Discord

## O que foi pedido

1. Seletor de seasons e weeks para compartilhar/exportar para o Discord.
2. Ao ler as pastas e ver `carro\Track Titan\2026\Season 4\Week 3\Circuit Park Zandvoort - Grand Prix\`,
   oferecer arrumar para o nosso padrão `carro\pista`.
3. Apagar backups: identificar datas dos setups atuais e dos backups, sugerir apagar,
   com opção de apagar todos ou escolher.
4. Apagar pastas vazias.
5. Listar duplicatas e deixar escolher qual cópia apagar.

## Onde fica cada coisa

Terceira linha da barra abaixo do painel superior:

| Botão | Faz |
|---|---|
| 🏁 Corrigir Track Titan | lista as pastas no formato Track Titan e move/copia para `carro\pista` |
| 👯 Duplicatas | lista grupos de .sto idênticos; você marca o que apagar |
| 🗄️ Backups | lista backups do programa e coisas com cara de backup na pasta de setups |
| 📁 Apagar pastas vazias | prévia + confirmação, só remove pasta sem NENHUM arquivo |

No grupo "3. SEASONS / SEMANAS": seletor de season (combo) ao lado de "1. Listar";
a lista mostra as semanas daquela season com a quantidade de setups; as marcações
sobrevivem à troca de season (dá para marcar W03 da 26S4 e W12 da 26S3 juntas).
Botão novo **📦 Pacote para Discord**.

Ao clicar em **1. ESCANEAR**, se houver pasta Track Titan ou backup para limpar, o
programa pergunta se quer revisar agora. Não pergunta nos re-escaneamentos
automáticos (depois de organizar, apagar etc.). Nada é movido ou apagado sem
confirmação.

## Track Titan (`NormalizadorPastas.DetectarTrackTitan / ExecutarTrackTitan`)

- Acha toda pasta com `.sto` direto dentro e um segmento "Track Titan" no caminho.
- Carro = pasta acima de "Track Titan"; pista = nome da pasta-folha pelo catálogo
  ("Circuit Park Zandvoort - Grand Prix" → `zandvoort`). Se a pasta não resolver,
  usa o consenso dos nomes dos .sto (todos têm que concordar).
- Season/semana saem das pastas `2026\Season 4\Week 3` → `26S4`, `03`.
- Destino `carro\pista\arquivo.sto`, **nome do arquivo preservado**. Mesmas regras
  de sempre: copia primeiro, apaga origem só depois (quando "Mover"); idêntico é
  reaproveitado; nome igual com conteúdo diferente ganha sufixo de hash.
- `.blap` e outros não-.sto ficam onde estão (contados no resumo).
- **Conflito nome × pasta**: na lista real havia 18 setups cujo NOME aponta outra
  pista que a PASTA (ex.: `HYMO_GTS_25S4_720S_Suzuka_sR.sto` dentro de
  `Mount Panorama Circuit`). Como já houve erro dos dois lados (ver Petit Le Mans
  abaixo), esses ficam no lugar e aparecem na coluna "Conflitos" e no relatório
  `Downloads\SinisterSetupManager\track_titan_<data>.txt`.
- Pasta com carro ou pista não identificados aparece em vermelho e não pode ser marcada.

**Teste com a lista real de 11.184 setups** (árvore recriada, um conteúdo único por arquivo):
1283 pastas, 74 nomes de pista do Track Titan distintos, **todos resolvidos**,
nenhum ambíguo; carro 100% igual à pasta de topo; 11.166 movidos, 18 conflitos
deixados, **conjunto de conteúdos idêntico antes e depois (nada perdido)**, 0 em
pasta de carro errada, 2.394 pastas vazias removidas, segunda execução não faz nada.

## Backups (`BackupManager.ListarBackups / ApagarBackups`, `BackupDetector.cs` novo)

Duas origens na mesma tela:

- **Programa** — os zips que o próprio app cria em `Documents\iRacing\setups_backup`
  a cada apagar/mover. Pré-marcados: mais de 7 dias, **sempre guardando os 3 mais novos**.
- **Na pasta de setups** — pastas chamadas `backup`, `bkp`, `old`, `antigo`, `copia`,
  `setups_backup`, `backup_2026...`; e .sto com `_backup`, `_old`, `- Copia`,
  `- Copy`, ` (2)` no nome. Para cada arquivo procura o "atual" (mesmo nome sem a
  marca) na mesma pasta e compara as datas:
  - atual mais novo (ou igual) → pré-marcado;
  - "backup" MAIS NOVO que o atual → desmarcado, em laranja, com aviso;
  - sem atual ao lado → desmarcado.
  Pastas de backup: pré-marcadas. `Gold`, `goldcoast_old_track`, `(2)b` não são pegos.

Cabeçalho mostra a data do setup atual mais recente, total de backups e espaço.
Botões: Apagar marcados / Apagar TODOS / Marcar / Desmarcar. Antes de apagar algo
de dentro da pasta de setups, cria um zip de segurança. Se a pasta escaneada
contém a própria `setups_backup` (escaneou `Documents\iRacing`), ela não é listada
duas vezes — senão o zip de segurança recém-criado iria junto.

### Bug corrigido no BackupManager (perda de backup)

- O nome do zip era fixado no construtor e o zip anterior de mesmo nome era
  **apagado** antes de criar o novo. O organizador guarda uma instância só, então
  organizar duas vezes na mesma sessão destruía o primeiro backup. Agora cada backup
  ganha nome novo e nunca apaga nada.
- `CriarBackupArquivos` copiava tudo solto pelo nome: dois `HYMO_R.sto` de pastas
  diferentes se sobrescreviam dentro do zip. Agora preserva o caminho relativo a
  partir da pasta comum (`carA/spa/HYMO_R.sto`, `carB/spa/HYMO_R.sto`).

## Duplicatas (`NormalizadorPastas.AgruparDuplicatas`)

Agrupa por SHA256 sem apagar nada. Sugestão pré-marcada = mesma regra automática da
rodada 11 (fica o de nome mais curto, depois o mais antigo), mas você muda o que
quiser. Grupos alternam cor; duplo clique abre a pasta no Explorer. Se marcar TODAS
as cópias de um grupo, a confirmação avisa em vermelho que o setup deixa de existir.
Zip de segurança antes de apagar. O checkbox antigo "remover duplicatas exatas" do
Padronizar continua lá (modo automático).

## Pastas vazias

Já existia (`RemoverPastasVazias`, rodada 8) atrelado ao checkbox "apagar pastas
vazias ao final". Agora também roda depois de: correção Track Titan (modo mover),
apagar backups, apagar duplicatas, apagar seasons. E ganhou botão próprio com prévia.

## Pacote para Discord (`ExportadorDiscord.cs` novo)

Marque as semanas → **📦 Pacote para Discord**. Gera na "Pasta de Exportação (para
Discord)" (a do painel 1):

- `Setups_26S4_W03_2026-09-28.zip` — já em `carro\pista\arquivo.sto` + `LEIA-ME.txt`
  explicando onde extrair; sem Track Titan/Season/Week/.blap.
- `..._mensagem_discord.txt` — e a mesma mensagem **já vai para a área de
  transferência**: no Discord é Ctrl+V e arrastar o zip.

Mensagem sempre ≤ 2000 caracteres (limite do Discord; se passar, corta e remete ao
LEIA-ME). Avisa se o zip passar de 10 MB (limite de anexo da conta gratuita).
Nunca move nem apaga os originais; exportar duas vezes não sobrescreve o zip anterior.

## Correções encontradas pelos testes com a lista real

1. **Season inventada** — setup sem season no nome recebia a season do CALENDÁRIO.
   Com o seletor de seasons, marcar a season atual para apagar levaria junto todo
   setup seu sem season no nome (ex.: `meu_favorito_v3.sto`). Agora a season fica
   vazia e esses setups não entram em nenhuma season. Nova fonte legítima: pastas
   `2026\Season 4` (Track Titan) → `26S4`.
2. **Tipo inventado + nomes colidindo** — tipo desconhecido virava "R"; e o nome novo
   só guardava o tipo de uma lista fixa + 3 termos. Na lista real, **4.808 arquivos
   diferentes caíam no mesmo nome novo** (ex.: `..._LeMans_sR` e `..._LeMans_sQ_4Lap`
   viravam os dois `HYMO_mclaren720sgt3_lemans_25S3_M24.sto`, e só o sufixo de hash
   separava). Agora o nome é `LOJA_carro_pista_season_` + **tudo o que sobrou do nome
   original**, na ordem e caixa originais (`..._25S3_M24_sR`, `..._25S3_M24_sQ_4Lap`).
   Token que virou carro/pista só sai se for mera grafia do oficial (`LeMans`, `720S`);
   se carrega informação (`N24`, `ROAR`, `Nords`) fica. Resultado: 4.808 → 40, e esses
   40 são o mesmo nome de verdade (mesmo arquivo baixado em duas semanas, ou a HYMO
   mandando `cEND` e `CEND`) — aí o hash de conteúdo resolve.
   Setups SEM loja continuam com o nome original + carro e pista (rodada 12), sem mudança.
3. `CE`, `EE` e `W` (sufixos HYMO GTS) reconhecidos como tipo. `DetectarTipo` agora usa
   a mesma lista de `EhTokenDeTipo` — eram duas listas separadas que já tinham divergido.
4. **Petit Le Mans** — `HYMO_PetitLemans_26S4_M4GT3_CR.sto` era detectado como Le Mans;
   a corrida é em Road Atlanta. Alias `petitlemans`/`petitlm` → `roadatlanta`.

## Verificação

- **Form1.cs agora é compilado** (antes só dava para revisar a olho, WinForms não
  compila no Linux): o projeto inteiro compila contra a API do System.Windows.Forms
  do Mono. Conferido que a verificação pega erro de verdade (propriedade com nome
  errado é acusada).
- Lógica: 48/48 (Track Titan com o layout exato do print, idempotência, duplicatas,
  detector de backups, BackupManager) e 20/20 (scanner + pacote Discord).
- Diferencial rodada 16 × 17 em 11.410 arquivos reais (lista completa +
  nao_identificados.csv): carro/pista mudaram em **2** — os dois Petit Le Mans. Nada mais.

---

# Rodada 17b — compilar e gerar instalador pelo cmd

Arquivos novos na raiz (ao lado do `.slnx`):

- `build.cmd` — confere o .NET SDK, faz `dotnet publish` (Release, win-x64, exe único
  com o .NET embutido: o PC de quem instala não precisa ter .NET) e gera o instalador
  com o Inno Setup. Se o Inno Setup não estiver instalado, instala pelo `winget` na
  primeira vez. `build.cmd 1.18.0` gera outra versão.
- `SinisterSetupManager.iss` — script do instalador (português/inglês, atalho no menu
  Iniciar, atalho opcional na área de trabalho, desinstalador).

Instala **por usuário** (`%LOCALAPPDATA%\Programs\Sinister Setup Manager`), sem pedir
administrador: o app grava config, catálogo, presets e aprendizado na própria pasta do
.exe, e em Arquivos de Programas o Windows bloquearia isso. Instalar versão nova por
cima mantém esses arquivos.

`.csproj`: ícone do .exe (`Assets\Sinister.ico`) e versão 1.17.0.
