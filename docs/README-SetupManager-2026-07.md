# Sinister Setup Manager

Aplicativo Windows Forms criado por **Rene Oliveira — Sinister Race Team** para organizar, proteger e gerenciar bibliotecas de setups `.sto` do iRacing.

## Requisitos para compilar

- Windows 10 ou Windows 11
- Visual Studio 2022
- Workload **Desenvolvimento para desktop com .NET**
- .NET 8 SDK

## Como abrir

1. Extraia o ZIP.
2. Abra `SinisterSetupManager.sln`.
3. Aguarde o Visual Studio carregar o projeto.
4. Pressione `Ctrl + Shift + B`.
5. Execute com `F5`.

O projeto não usa pacotes NuGet externos.

## Primeira execução e idiomas

Antes da interface principal, o aplicativo mostra a seleção de idioma:

- English — bandeiras dos Estados Unidos e Reino Unido;
- Português — bandeiras do Brasil e Portugal.

A escolha fica salva em:

```text
%LocalAppData%\SinisterSetupManager\settings.json
```

O idioma pode ser alterado depois na aba **Sobre / About**. O aplicativo reinicia para aplicar a troca.

## Organização

O app pode:

- importar uma pasta externa;
- reorganizar diretamente `Documents\iRacing\setups`;
- separar por carro;
- separar por pista;
- separar por loja;
- separar por season opcionalmente;
- preservar o nome original por padrão;
- sugerir nomes para arquivos genéricos;
- renomear somente quando o usuário escolher.

Estrutura padrão:

```text
Documents\iRacing\setups\<carro>\<pista>\<loja>\arquivo-original.sto
```

## Ordenação da tabela

Clique nos títulos das colunas para ordenar por:

- arquivo;
- carro;
- pista;
- loja;
- season;
- tipo;
- nome sugerido;
- nome usado;
- status;
- destino.

O primeiro clique ordena em ordem crescente e o segundo em ordem decrescente. O mesmo comportamento existe nas abas de limpeza e backups.

## Duplicatas

As duplicatas são detectadas por SHA-256 do conteúdo, não apenas pelo nome.

Na aba de organização:

1. clique em **Selecionar duplicatas**;
2. revise as linhas marcadas;
3. clique em **Remover duplicatas**.

Os arquivos não são apagados definitivamente. Eles são movidos para um backup como:

```text
Documents\iRacing\setups\setup_backup\2026-07-23_20-30-00_Remocao_Duplicatas
```

A cópia idêntica indicada pelo aplicativo permanece ativa.

## Correção importante de autoduplicata

Quando uma pasta acima de `setups`, como `Documents\iRacing`, é escaneada, o app ignora o próprio caminho do arquivo ao comparar com a biblioteca ativa. Assim, um arquivo não é classificado como duplicata de si mesmo.

## Backups

Antes de organizar, limpar seasons ou remover duplicatas, os arquivos originais são movidos para:

```text
Documents\iRacing\setups\setup_backup\<data_hora_operação>
```

Cada backup contém:

```text
manifest.json
Originals\
```

A aba de backups permite:

- abrir a pasta;
- restaurar;
- selecionar vários backups;
- enviar backups selecionados para a Lixeira do Windows.

## Limpeza de seasons

Um setup antigo só entra como candidato quando existe uma season mais nova para:

```text
mesmo carro + mesma pista
```

Opcionalmente, também pode ser exigida a mesma loja.

Setups sem season identificada e possíveis eventos especiais permanecem protegidos.

## Relatórios de não identificados

Cada escaneamento e cada organização geram um relatório em:

```text
Documents\iRacing\setups\Setup Manager\Logs\Não Identificados\
```

Cada pasta de relatório contém:

```text
unidentified.csv
unidentified.json
manual_corrections.json
app_version.txt
```

O relatório registra caminhos relativos, não expõe o nome do usuário do Windows e não inclui o conteúdo do `.sto`.

Na aba **Logs**, o botão **Exportar não identificados** cria um ZIP com o relatório mais recente para ajudar a cadastrar carros, pistas e lojas em atualizações futuras.

## Tipos reconhecidos

- `ER`: Esports Race
- `CR`: configuração mais segura
- `EE`: endurance com 100% da capacidade do tanque
- `WR`: chuva / Wet Race

## Sobre / About

A aba mostra:

- Sinister Setup Manager;
- versão 1.1.1;
- Rene Oliveira;
- Sinister Race Team;
- idioma;
- aviso de independência em relação ao iRacing;
- botão de doação PayPal.

O link do PayPal ainda está vazio em:

```text
Services\AppInfo.cs
```

Preencha `PayPalDonationUrl` com o endereço exato antes da distribuição pública.

## Fora desta versão

A sugestão de apagar setups sem uso há 15 dias foi deixada de fora intencionalmente.


## Grupos de setup compartilhado

O Manager replica automaticamente um setup detectado para todos os carros compatíveis:

- NASCAR A: Chevrolet Camaro, Ford Mustang e Toyota Camry;
- NASCAR B: Chevrolet Camaro, Ford Mustang e Toyota Supra;
- NASCAR C: Chevrolet Silverado, Ford F-150, Toyota Tundra e RAM (`trucks ram2026`);
- Super Formula SF23: Honda e Toyota.

O nome original é preservado. Cada destino é validado por SHA-256 para evitar cópias idênticas e nenhuma versão diferente é sobrescrita.
