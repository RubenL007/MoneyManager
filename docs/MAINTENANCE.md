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
| Criação a partir da listagem | O callback em `SearchView.razor` devolve a tarefa de criação ao Blazor. | Criar uma folha para um mês em falta e confirmar que aparece uma única vez sem recarregar a página. Selecionar outro dia do mesmo mês e confirmar que o botão de criação fica inativo. |
| Dois pedidos simultâneos para o mesmo mês | A consulta e a inserção são operações separadas. A existência de um índice único não foi confirmada. | Guardar apenas uma folha por utilizador e período, permitindo o mesmo mês a outro utilizador. |

**Regras ainda por decidir.** Definir se a data de fim inclui o próprio dia, qual o fuso horário que determina o mês e como tratar dias inexistentes. Uma opção é cobrar no último dia disponível e preservar o dia original nos meses seguintes. Testar janeiro, fevereiro e março em sequência. Verificar também uma cobrança posterior à data de fim dentro do mesmo mês.

## Prioridades de manutenção

1. **Validar a migração para .NET 10.** Em desenvolvimento, abrir a aplicação sem sessão e confirmar o redirecionamento para autenticação. Entrar com uma conta de teste, abrir uma folha fictícia, gravar uma despesa e confirmar o total após recarregar. Terminar sessão e confirmar que o acesso direto à folha volta a exigir autenticação.
2. **Proteger os dados de cada utilizador — validado nos serviços com identidades fictícias.** Consultar a [decisão sobre identidade](DECISIONS.md).
   - **Identidade.** Rejeitar antes da consulta uma sessão anónima, a ausência de ambos os identificadores, um identificador só com espaços e um `oid` vazio mesmo com alternativa válida. Os quatro casos passaram.
   - **Isolamento.** Numa base local nova, criar uma conta de A e uma folha de janeiro de 2030 por utilizador. Com B, tentar ler, editar e eliminar os registos de A pelo identificador. Confirmar que continuam intactos. Com A, editar enviando `UserId` de B e verificar que os registos continuam em A. Eliminar os registos de A e confirmar que a folha de B permanece.
   - **Resultado.** Antes da correção, a edição da conta por A transferia-a para B. Após a correção, os testes de contas e folhas passaram. A configuração de A também manteve o proprietário após edição. Falta validar na interface com duas sessões reais de teste.
3. **Corrigir as recorrências com testes.** Extrair o cálculo das datas para uma função independente do MongoDB. Cobrir os casos da tabela, a primeira cobrança, intervalos trimestrais e renovações anuais.
4. **Preservar a precisão monetária.** Existem valores em `double`, incluindo `SubscriptionModel.Value` e `CategoryModel.TotalSpent`. Avaliar `decimal` e BSON Decimal128. Antes de migrar, definir arredondamentos, testar uma cópia dos dados e comparar os totais por folha antes e depois.
5. **Melhorar a persistência e a resposta da interface.** Verificar índices e duplicados antes de introduzir uma chave única por utilizador e mês normalizado. Avaliar conflitos em gravações com `ReplaceOne`. Substituir gradualmente `.Result` e operações síncronas por `await` desde a página até ao MongoDB.
6. **Rever dependências e código obsoleto (prioridade média).** Antes de remover pacotes ou símbolos, verificar referências diretas e indiretas, incluindo Razor, injeção de dependências e recursos estáticos. Validar cada remoção com um restauro limpo, compilações Debug e Release sem erros nem avisos e testes das funcionalidades afetadas, incluindo gráficos e exportação para Excel quando aplicável.
7. **Avaliar a modernização do Blazor Server (prioridade baixa).** Comparar a arquitetura atual com uma Blazor Web App com interatividade no servidor. Registar benefícios, custos, riscos e a decisão de manter ou migrar. Num eventual protótipo, confirmar com dados fictícios que a autenticação, a navegação, os gráficos Radzen e os totais das folhas funcionam após recarregar a página e restabelecer a ligação.
8. **Definir a política de seleção do SDK com `global.json` (prioridade baixa).** Escolher a versão de referência e as regras de avanço automático (`rollForward`). Na raiz da solução, confirmar com `dotnet --version` a seleção prevista quando existem vários SDK instalados e quando falta a versão de referência. Validar o restauro e as compilações Debug e Release para `net10.0` sem erros nem avisos na linha de comandos e no Visual Studio.

## Como manter este guia atualizado

Ao corrigir um problema, regista o teste que comprova a correção e a revisão correspondente. Atualiza o [mapa](ARCHITECTURE.md) se mudares nomes de coleções ou serviços. Guarda em [DECISIONS.md](DECISIONS.md) as decisões sobre datas, dinheiro e identidade para que a próxima alteração preserve as regras acordadas.
