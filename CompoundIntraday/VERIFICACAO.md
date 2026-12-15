# Verificação — Compound Intraday 2.0 — 15/10/2026

## Resultado

20 testes automatizados aprovados, sem falhas:

- Migração do histórico antigo, data e capital editáveis sem perda de registros.
- Contas independentes: vazio não presume despesa; zero é definição explícita.
- Aportes futuros nas datas corretas, incluindo domingo antes de segunda; registro real sem duplicação.
- Reserva, devolução e pagamento conservam saldos e abatem orçamento pela competência correta.
- Reserva antecipada de dezembro/janeiro, pagamento em 05/01 durante a pausa e retomada em 18/01 após fim inclusivo em 15/01.
- Compras esperam provisão elegível e mantêm contratos da estratégia.
- Dinheiro livre sem duplo desconto da reserva; Jornada customizada e referência preservada de 100 acertos/R$64.280.
- Nenhuma operação fictícia quando o capital não permite um contrato.

## Interface

Navegador oculto: despesas mensais, seis ritmos da Jornada, data/capital personalizados e desmarcação automática ao editar a base, transferência para reserva, pagamento com competência, mudança da data global para 16/10 e exportação/restauração JSON com 4 registros sintéticos. Testes isolados do histórico real.

Pacote JavaScript Android aberto no navegador: Jornada e Carteira renderizaram. Layout com largura 390px sem transbordamento horizontal (largura útil 375px). Nenhum erro/alerta de console na tela final. Prévia salva com meses vazios e sem dados de teste.

## Android

- Versão 2.0/código4, pacote br.com.rene.compoundintraday, mínimo API24, destino API35.
- Compilação concluída e assinatura v2/v3 validada com o mesmo certificado anterior.
- Mantida a estrutura da v1.2: LauncherActivity nativa, painel privado :panel, renderização por software e diagnóstico local.
- HTML, JavaScript, CSS e DEX presentes; caminhos dos assets normalizados.
- SHA256: 7C37E2AF7D21D43EB1DCF3147E33AB8A5327616F85B3048EADF5E7BF988E7DFF.

Usuário confirmou abertura e funcionamento da v1.2 no celular. V2.0 ainda não executada em aparelho físico. Não houve nova tentativa de emulador ou alteração de virtualização/segurança. Instalar por cima preserva histórico; exporte JSON antes.

## Limites

Meses não definidos ficam fora dos cálculos e geram aviso. Projeções são hipóteses de acertos consecutivos. Calendário 2026 verificado na B3; posteriores estimados e editáveis. Reservas e pagamentos automáticos afetam a simulação; histórico real exige registro. APK e web não sincronizam automaticamente.
