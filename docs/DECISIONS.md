# MoneyManager — decisões

## Validação sem projeto de testes

Por decisão do responsável do projeto, usar compilação, verificações existentes e cenários manuais reproduzíveis. Para cada correção, indicar dados fictícios, passos, resultado esperado e resultado observado. Se faltar ambiente, identificar o que ficou por validar. Consultar os [casos de regressão](MAINTENANCE.md).

## Identidade e propriedade dos documentos

Os oito serviços usam a identidade autenticada para filtrar documentos e definir o proprietário nas inserções e substituições. O estado de autenticação tem de estar disponível no momento da operação síncrona. A chave continua a ser `oid` ou, apenas na sua ausência, `NameIdentifier`, na mesma identidade. Um valor vazio ou só com espaços invalida a operação.

Não houve migração de dados. Antes de alterar a chave, verificar os tenants aceites e a correspondência com os documentos existentes. Os [testes de isolamento](MAINTENANCE.md) cobrem utilizadores com identificadores distintos.

## Calendário das subscrições

Na criação da folha, usar a data civil de cada valor sem converter o fuso horário. Incluir o dia de fim completo. Sem data de fim, não há limite superior.

No mês de início, cobrar apenas na data de início. Nos restantes meses, calcular cada renovação a partir de `RenewalDate`, respeitando o intervalo mensal ou anual. Não antecipar renovações nem renovar com intervalos não positivos. Se o dia não existir, usar o último dia do mês e recuperar o dia original logo que possível. Assim, fevereiro não desloca as cobranças seguintes.

Estas regras aplicam-se a novas folhas. As folhas já guardadas mantêm as despesas originais. Ver os [cenários de regressão](MAINTENANCE.md).

## Precisão monetária

Usar `decimal` para montantes, unidades, preços e totais e BSON Decimal128 para a gravação. Preservar a precisão disponível em `decimal` sem arredondar a cêntimos durante o cálculo ou a gravação. Arredondar apenas na apresentação monetária.

Os documentos anteriores são de teste. Não há migração nem garantia de compatibilidade com versões antigas. No ensaio em `4f95dde`, os modelos com `double` rejeitaram três das cinco cópias sintéticas com despesas Decimal128.

Na exportação de folhas mensais, manter células numéricas com formato monetário quando o valor se conserva com 15 algarismos significativos. Caso contrário, exportar texto com separador decimal invariável para evitar perda de dígitos. Estas células de texto ficam fora das somas automáticas do Excel.

### Regressão com dados fictícios

1. Configurar estimativas de receita de 12 345 678 901 234,56 e de despesa de 1,1234567890123456789. Criar uma folha sem cobranças, com receita de 1,005 e despesas de 0,1 e 0,2.
2. Após reler do MongoDB, confirmar despesas de 0,3, saldo de 0,705 e estimativas intactas. Inspecionar os tipos BSON de estimativa, receita e despesa.
3. Exportar e reabrir o livro. Confirmar que 0,3 e 1,005 são números e que as duas estimativas preservam todos os dígitos como texto.
4. Alterar a estimativa de despesa para −0,00000001, gravar e reler. O valor deve permanecer exato.

Os quatro passos passaram numa base local nova, com edição pelo adaptador da tabela e reabertura do livro com ClosedXML. A interação no navegador e a apresentação dos gráficos ficam por verificar.

## Concorrência das folhas mensais

Em `MonthsSheets`, o índice único parcial `UniqueUserPeriod` cobre `UserId` e `Period` (ano × 100 + mês civil) quando o período existe. A primeira criação ou atualização por instância do serviço assegura o índice. O utilizador MongoDB precisa de permissão para criar índices. Confirmar os índices e eventuais duplicados antes de usar uma base existente. Se já houver chaves normalizadas repetidas, o MongoDB recusa a criação do índice.

As folhas antigas sem período ficam fora do índice. O serviço consulta as datas antigas do utilizador antes de criar ou atualizar uma folha antiga. A gravação individual acrescenta os novos campos. Não há migração em massa nem remoção automática de duplicados. Evitar gravações simultâneas por versões antigas da aplicação.

A atualização e a eliminação exigem o proprietário, o identificador e a mesma `Revision` lida pelo cliente. Uma atualização incrementa a versão atomicamente e conserva a data da folha. Em conflito, não se sobrepõem alterações. Ver [cenários de regressão](MAINTENANCE.md).

## Registo futuro

Para decisões sobre datas, dinheiro, identidade ou arquitetura, indicar a decisão, motivo, consequências, compatibilidade e referência quando disponível.
