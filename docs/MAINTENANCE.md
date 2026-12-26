# MoneyManager — folhas mensais e manutenção (d314bdb)

## O que acontece ao criar uma folha

1. A página chama `AddNewMonthSheetAsync`. No serviço, `CreateMonthSheetAsync` obtém a identidade e verifica se o utilizador tem uma folha antiga sem `Period` para o mesmo mês civil.
2. O serviço copia categorias e estimativas da configuração. Se não existir, usa os valores predefinidos em memória.
3. [SubscriptionSchedule](../MoneyManager/Data/Models/Subscriptions/SubscriptionSchedule.cs) calcula a data de cobrança de cada subscrição para o mês da folha, sem consultar o MongoDB.
4. O serviço reutiliza a categoria `Subscriptions` ou cria-a na primeira cobrança. Guarda a folha com as despesas incorporadas em `MonthsSheets`. Uma categoria predefinida mantém-se mesmo sem cobranças.

Ao investigar uma despesa em falta, verifica o utilizador, as datas da subscrição, o intervalo, a categoria e o documento guardado. Usa uma base de testes e um período ainda sem folha. O índice único impede a inserção de folhas novas repetidas mesmo com pedidos simultâneos.

## Testes de regressão

Para repetir os casos de calendário, usa uma subscrição fictícia de 2 € por cenário numa folha sem outras despesas. Confirma após recarregar que cada cobrança aumenta o total em 2 € e que os meses sem cobrança mantêm o total a zero.

| Caso | Cenário | Critério de aceitação |
| --- | --- | --- |
| Mensal sem fim | Renovação a 31/12/2026, intervalo 1. | Uma despesa em 31/12, 31/01, 28/02, 31/03 e 30/04. |
| Mudança de ano | Renovação a 10/12/2026 e fim a 01/01/2027. | Cobrar em dezembro e excluir janeiro. |
| Categoria predefinida | Configurar `Subscriptions` antes de criar a folha. | Preservar o identificador e acrescentar as despesas sem duplicar a categoria. |
| Anual | Renovação a 29/02/2024. | Cobrar a 28/02/2027 e 29/02/2028. |
| Trimestral | Renovação a 31/01/2027, intervalo mensal 3. | Cobrar em janeiro e a 30 de abril, sem cobranças em fevereiro ou março. |
| Primeira cobrança | Início a 10/01/2027 e renovação a 22/01/2027. | Cobrar apenas no dia 10 em janeiro. |
| Fim inclusivo | Fim a 15/01/2027. Testar renovações a 15 e a 16. | Incluir apenas a do dia 15. |
| Data civil | Renovação a 01/03/2027 às 00h15 com desvio +12h e fim nesse dia. | Cobrar em março, sem antecipar para fevereiro. |
| Criação a partir da listagem | O callback em `SearchView.razor` devolve a tarefa de criação ao Blazor. | Criar uma folha para um mês em falta e confirmar que aparece uma única vez sem recarregar a página. Selecionar outro dia do mesmo mês e confirmar que o botão de criação fica inativo. |
| Pedidos simultâneos | Lançar 12 criações de A para dias 1 a 12 de janeiro de 2032 com desvio +12h. Repetir o mês com B. | Uma folha por utilizador. Antes da correção, 12 pedidos de A criaram 12 folhas. Após a correção, apenas um teve sucesso. |
| Conflito de gravação | Ler a mesma folha duas vezes. Gravar 123 na primeira cópia e tentar gravar 456 e eliminar com a segunda. | Preservar 123 e rejeitar as duas operações desatualizadas. A versão atual permite eliminar. |
| Folhas antigas | Usar documentos fictícios sem `Period` nem `Revision`. Repetir com uma folha e com duas do mesmo mês. | Bloquear outra criação. Permitir atualizar a folha isolada. Se houver duplicados antigos, preservar ambos e recusar a atualização até resolução. |
| Interface em duas sessões (por validar) | Abrir a mesma folha em dois separadores, editar em ambos e gravar em sequência. | Mostrar o conflito no segundo separador, manter as edições visíveis e permitir copiar antes de recarregar. |

## Prioridades de manutenção

1. **Validar a migração para .NET 10 — concluído na revisão `ded068e`.**
   - **Compilação.** Com o SDK 11.0.101, o projeto compilou em Debug e Release em pastas temporárias, sem erros nem avisos.
   - **Acesso sem sessão.** Em desenvolvimento, a página inicial e o endereço direto de uma folha redirecionaram para autenticação (HTTP 302). Os scripts do Blazor e do Radzen responderam com HTTP 200.
   - **Teste manual confirmado pelo utilizador.** Numa base de testes isolada, foi possível iniciar sessão, abrir uma folha fictícia e gravar uma despesa. O total manteve-se correto após recarregar a página. Depois de terminar sessão, o acesso direto à folha voltou a exigir autenticação.
2. **Proteger os dados de cada utilizador — validado nos serviços com identidades fictícias.** Consultar a [decisão sobre identidade](DECISIONS.md).
   - **Identidade.** Rejeitar antes da consulta uma sessão anónima, a ausência de ambos os identificadores, um identificador só com espaços e um `oid` vazio mesmo com alternativa válida. Os quatro casos passaram.
   - **Isolamento.** Numa base local nova, criar uma conta de A e uma folha de janeiro de 2030 por utilizador. Com B, tentar ler, editar e eliminar os registos de A pelo identificador. Confirmar que continuam intactos. Com A, editar enviando `UserId` de B e verificar que os registos continuam em A. Eliminar os registos de A e confirmar que a folha de B permanece.
   - **Resultado.** Antes da correção, a edição da conta por A transferia-a para B. Após a correção, os testes de contas e folhas passaram. A configuração de A também manteve o proprietário após edição. Falta validar na interface com duas sessões reais de teste.
3. **Recorrências corrigidas e validadas nos serviços.** Em MongoDB local, as seis folhas de dezembro de 2026 a abril de 2027 e de fevereiro de 2028 apresentaram as despesas, datas e totais esperados. Foram também verificadas a exclusão de renovações futuras e de intervalos iguais a zero e a reutilização da categoria. Consultar as [regras de calendário](DECISIONS.md).
4. **Precisão monetária — implementada sem migração dos dados de teste.** Cálculos em `decimal` e gravação em BSON Decimal128. Ver [decisão e testes de persistência e exportação](DECISIONS.md).
5. **Persistência e interface — fluxo mensal validado nos serviços.** A criação, consulta, atualização e eliminação de folhas, as pesquisas associadas e a criação de saldos usam operações assíncronas. Os testes de concorrência, isolamento e cancelamento passaram em MongoDB local. Validar visualmente os cenários acima. A conversão dos restantes fluxos síncronos é gradual. Ver [índice e controlo de versões](DECISIONS.md).
6. **Dependências e código obsoleto — revisão concluída.** Removidos `ClosedXML.Report`, `Newtonsoft.Json` e o modelo sem referências `UserAuthenticationModel`. As exportações usam diretamente `ClosedXML`. Mantiveram-se as referências de autenticação e criptografia que fixam versões superiores às transitivas.
   - **Validação.** Restauros limpos e compilações Debug e Release sem erros nem avisos no projeto. A auditoria NuGet não assinalou vulnerabilidades nas dependências diretas ou transitivas. O gráfico circular Radzen gerou HTML no servidor. A interação no navegador ficou por verificar.
   - **Regressão Excel.** Exportar duas vezes a mesma lista de contas fictícias sem sair da página. Reabrir ambos os livros e confirmar o cabeçalho na primeira linha e a primeira conta na segunda. O teste passou, tal como a [verificação dos montantes na folha mensal](DECISIONS.md). O separador genérico passou de `Weather Forecast` para `Money Manager`.
7. **Avaliar a modernização do Blazor Server (prioridade baixa).** Comparar a arquitetura atual com uma Blazor Web App com interatividade no servidor. Registar benefícios, custos, riscos e a decisão de manter ou migrar. Num eventual protótipo, confirmar com dados fictícios que a autenticação, a navegação, os gráficos Radzen e os totais das folhas funcionam após recarregar a página e restabelecer a ligação.
8. **Definir a política de seleção do SDK com `global.json` (prioridade baixa).** Escolher a versão de referência e as regras de avanço automático (`rollForward`). Na raiz da solução, confirmar com `dotnet --version` a seleção prevista quando existem vários SDK instalados e quando falta a versão de referência. Validar o restauro e as compilações Debug e Release para `net10.0` sem erros nem avisos na linha de comandos e no Visual Studio.

## Como manter este guia atualizado

Ao corrigir um problema, regista o teste que comprova a correção e a revisão correspondente. Atualiza o [mapa](ARCHITECTURE.md) se mudares nomes de coleções ou serviços. Guarda em [DECISIONS.md](DECISIONS.md) as decisões sobre datas, dinheiro e identidade para que a próxima alteração preserve as regras acordadas.
