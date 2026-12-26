# MoneyManager — folhas mensais e manutenção (d314bdb)

## O que acontece ao criar uma folha

1. A página chama `AddNewMonthSheetAsync`. No serviço, `CreateMonthSheet` obtém o identificador do utilizador e procura uma folha com o mesmo identificador ou período para esse utilizador.
2. Quando a folha ainda não existe, o serviço copia as categorias e estimativas da configuração.
3. O serviço consulta as subscrições e tenta acrescentar uma despesa por cobrança aplicável à categoria `Subscriptions`. A primeira cobrança e as renovações seguem caminhos diferentes.
4. O serviço remove categorias vazias com esse nome e insere a folha em `MonthsSheets`. As despesas ficam incorporadas nas categorias da folha.

Ao investigar uma despesa em falta, verifica por esta ordem o utilizador, o filtro de datas, a regra de recorrência, a categoria de destino e o documento guardado. Para repetir o teste, usa um período ainda sem folha numa base de testes. A criação verifica duplicados antes de processar as subscrições.

## Problemas a verificar e testes de regressão

Os casos seguintes resultam da leitura do código. Os resultados esperados servem de critérios para validar futuras correções.

| Caso | Comportamento observado no código | Critério de aceitação |
| --- | --- | --- |
| Subscrição ativa sem fim | O filtro exige `EndDate != null`. | Uma cobrança devida nesse mês aparece exatamente uma vez. |
| Dezembro de 2026 com fim em janeiro de 2027 | O filtro compara ano e mês separadamente. Janeiro tem um número inferior a dezembro. | A cobrança de dezembro é incluída se estiver no período ativo. |
| Categoria predefinida `Subscriptions` | O serviço verifica o nome, mas procura depois o identificador de uma categoria recém-criada. O `First()` pode falhar. | Reutilizar a categoria existente, preservar o seu identificador e acrescentar a despesa sem duplicar a categoria. |
| Renovação a 31 num mês curto ou a 29 de fevereiro num ano comum | O construtor de data recebe diretamente o dia original, que pode ser inválido. | Aplicar a regra de calendário acordada sem lançar exceções. |
| Criação a partir da listagem | O callback em `SearchView.razor` chama `AddNewMonthSheetAsync` sem aguardar a conclusão. Aviso CS4014. | O callback aguarda a operação e a interface reflete o resultado ou apresenta o erro. |
| Dois pedidos simultâneos para o mesmo mês | A consulta e a inserção são operações separadas. A existência de um índice único não foi confirmada. | Guardar apenas uma folha por utilizador e período, permitindo o mesmo mês a outro utilizador. |

**Regras ainda por decidir.** Definir se a data de fim inclui o próprio dia, qual o fuso horário que determina o mês e como tratar dias inexistentes. Uma opção é cobrar no último dia disponível e preservar o dia original nos meses seguintes. Testar janeiro, fevereiro e março em sequência. Verificar também uma cobrança posterior à data de fim dentro do mesmo mês.

## Prioridades de manutenção

1. **Atualizar a autenticação e o runtime.** A compilação sinalizou NU1902 para Microsoft.Identity.Web 3.8.4. O [aviso GHSA-699m-v2jh-245p](https://github.com/advisories/GHSA-699m-v2jh-245p) identifica correções em 3.16.0 e 4.16.1. Confirmar versões compatíveis com Microsoft.Identity.Web.UI e testar entrada e saída. O .NET 6 terminou o suporte em 2024. Avaliar .NET 10 LTS e verificar a [política de suporte](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) antes da migração.
2. **Proteger os dados de cada utilizador.** O serviço procura `oid` e usa `NameIdentifier` como alternativa. Pode devolver `null`. O operador `!` não valida o valor em execução. Rejeitar operações sem identidade válida e testar leitura, edição e eliminação com dois utilizadores. Antes de mudar a chave de identidade, verificar a correspondência com os documentos existentes e com os tenants aceites.
3. **Corrigir as recorrências com testes.** Extrair o cálculo das datas para uma função independente do MongoDB. Cobrir os casos da tabela, a primeira cobrança, intervalos trimestrais e renovações anuais.
4. **Preservar a precisão monetária.** Existem valores em `double`, incluindo `SubscriptionModel.Value` e `CategoryModel.TotalSpent`. Avaliar `decimal` e BSON Decimal128. Antes de migrar, definir arredondamentos, testar uma cópia dos dados e comparar os totais por folha antes e depois.
5. **Melhorar a persistência e a resposta da interface.** Verificar índices e duplicados antes de introduzir uma chave única por utilizador e mês normalizado. Avaliar conflitos em gravações com `ReplaceOne`. Substituir gradualmente `.Result` e operações síncronas por `await` desde a página até ao MongoDB.

## Como manter este guia atualizado

Ao corrigir um problema, regista o teste que comprova a correção e a revisão correspondente. Atualiza o [mapa](ARCHITECTURE.md) se mudares nomes de coleções ou serviços. Guarda em [DECISIONS.md](DECISIONS.md) as decisões sobre datas, dinheiro e identidade para que a próxima alteração preserve as regras acordadas.
