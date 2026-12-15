# Lastro (MAUI Android, .NET 10)

## Rodar
Abra `Lastro.slnx` no Visual Studio, ou com o celular plugado (depuração USB ligada):
`dotnet build Lastro\Lastro.csproj -t:Run -f net10.0-android`

## Primeiro uso
Aba **Config**: capital inicial, capital exigido por contrato, taxas.
Aba **Metas**: valores reais do G29 e da GPU.

## Regras de cálculo
- Saldo = capital inicial + resultado das operações + aportes − retiradas (gastos pagos e compras).
- Gastos do mês ainda não pagos ficam reservados e não contam para subir contratos.
- Contratos = capital livre ÷ capital por contrato, limitado pelo teto da etapa atual.
  Recalcula a cada operação registrada, então sobe no meio do dia.
- Etapa de capital fecha sozinha ao atingir o alvo.
- Meta material enche só com o que passa do capital da etapa anterior; se vier drawdown,
  a meta encolhe antes do capital de operação. Botão **Comprei** tira o valor do saldo.
- Gastos com dia 30 vencem no último dia em fevereiro.
