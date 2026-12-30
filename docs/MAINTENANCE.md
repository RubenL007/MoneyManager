# MoneyManager — folhas mensais e manutenção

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

## Fase 1 — intervenções até à v2.0.0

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
5. **Persistência e interface — fluxo mensal validado nos serviços.** A criação, consulta, atualização e eliminação de folhas, as pesquisas associadas e a criação de saldos usam operações assíncronas. Os testes de concorrência, isolamento e cancelamento passaram em MongoDB local. Validar visualmente os cenários acima. A conversão dos restantes serviços está registada no ponto 17. Ver [índice e controlo de versões](DECISIONS.md).
6. **Dependências e código obsoleto — revisão concluída.** Removidos `ClosedXML.Report`, `Newtonsoft.Json` e o modelo sem referências `UserAuthenticationModel`. As exportações usam diretamente `ClosedXML`. Mantiveram-se as referências de autenticação e criptografia que fixam versões superiores às transitivas.
   - **Validação.** Restauros limpos e compilações Debug e Release sem erros nem avisos no projeto. A auditoria NuGet não assinalou vulnerabilidades nas dependências diretas ou transitivas. O gráfico circular Radzen gerou HTML no servidor. A interação no navegador ficou por verificar.
   - **Regressão Excel.** Exportar duas vezes a mesma lista de contas fictícias sem sair da página. Reabrir ambos os livros e confirmar o cabeçalho na primeira linha e a primeira conta na segunda. O teste passou, tal como a [verificação dos montantes na folha mensal](DECISIONS.md). O separador genérico passou de `Weather Forecast` para `Money Manager`.
7. **Modernização do Blazor Server — avaliação concluída.** Manter a arquitetura atual nesta fase. Consultar a [comparação e os critérios para um futuro protótipo](DECISIONS.md). Não foi realizada uma migração nem um protótipo.
8. **Seleção do SDK — definida e validada.** O [global.json](../global.json) seleciona um SDK estável da série 11.0 para compilar a aplicação em `net10.0`. Consultar a [decisão e os cenários de validação](DECISIONS.md).

## Fase 2 — proposta para revisão

Auditoria de `v2.0.0` (`dcc579d`). A ordem privilegia a prevenção de perda de dados, a privacidade e a exatidão dos registos. Os pontos 9 e 10 foram implementados após a auditoria. Os números indicam a ordem proposta de execução.

### Alcance e resultados

- **Código revisto.** Solução, dependências, arranque, autenticação, oito serviços MongoDB, modelos, páginas Blazor, componentes, gráficos, exportação, recursos estáticos e documentação. Ver o [mapa do projeto](ARCHITECTURE.md).
- **Ensaios locais.** Restauro e compilações Debug e Release do projeto sem erros nem avisos. A auditoria NuGet não assinalou vulnerabilidades diretas ou transitivas nas fontes consultadas. O programa temporário de verificação emitiu o aviso `CS1701` sobre a referência LINQ do driver. Não foi criado um projeto de testes.
- **Regressões que passaram.** Identidades fictícias distintas, unicidade e conflitos nas folhas mensais, seis cenários de recorrência, Decimal128, reabertura de livros Excel, cancelamento de consulta e geração de HTML do gráfico circular. Estes testes não cobrem todos os casos abaixo.
- **Limites.** Dados sintéticos em bases locais novas. Não se executou a limpeza da demonstração nem se acedeu a produção. Não se repetiram nesta auditoria os testes no navegador com contas reais. Não foram inspecionados os segredos, a configuração efetiva do Azure, os índices de produção ou os backups. Os resultados de concorrência podem variar entre execuções.

### Prioridade crítica — evitar perda de dados e rever acessos

#### 9. Isolar a demonstração — implementado, em revisão

Na versão auditada, a ativação apagava dados pessoais. O [botão de demonstração](../MoneyManager/Shared/Demo/DemoControls.razor) passou a pedir confirmação antes de criar os [exemplos](../MoneyManager/Shared/Demo/DemoData.cs) numa base separada. A limpeza de dados pessoais foi retirada desta página. Ver [decisão e permissões](DECISIONS.md).

**Verificação local.** MongoDB local com dados sintéticos e navegador simulado. Passaram o cancelamento, a confirmação, a criação inicial, a recuperação da sessão, o isolamento entre utilizadores, a reposição, a saída e a indisponibilidade da base ao entrar e sair.

**Regressão manual pendente.** Usar uma instância de teste com duas contas e sem a base de demonstração. Cancelar e verificar que a base continua ausente. Confirmar e procurar a faixa de demonstração, quatro folhas e três saldos. Alterar um exemplo, recarregar e verificar a persistência. Repor e sair, verificando os originais das duas contas e a independência da segunda sessão. Repetir a ativação sem permissões na base de demonstração e confirmar que surge um erro e que a base pessoal permanece intacta.

#### 10. Rever configuração, segredos e identidade entre organizações

**Implementado.** O [arranque](../MoneyManager/Program.cs) usa a [configuração predefinida](ARCHITECTURE.md), valida os campos essenciais e fecha a ligação Blazor quando a autenticação expira. Nos dois ficheiros de configuração revistos no histórico local, o campo de segredo continha texto de exemplo. Não foram identificadas credenciais MongoDB nesses ficheiros. Revogar e substituir qualquer credencial cuja exposição seja confirmada.

**Verificado.** Numa cópia limpa sem JSON local, o arranque com variáveis de ambiente sintéticas funcionou. Retirar individualmente os quatro campos obrigatórios, usar HTTP na autoridade ou fornecer uma ligação ou nome de base inválidos impediu o arranque. Os marcadores fictícios dos valores inválidos não apareceram nos registos.

**Identidade verificada localmente.** Com Microsoft.Identity.Web 4.19.0, uma autoridade específica de Entra External ID e metadados simulados, o validador aceitou o token do tenant esperado e rejeitou o de outro tenant com o mesmo identificador de utilizador. Rejeitou também um token expirado e outro destinado a outra aplicação. Mantém-se a [chave de proprietário](DECISIONS.md) sem migração ou validação redundante. Reavaliar antes de permitir vários tenants.

**Limites.** O ensaio não contactou o Azure nem simulou a expiração de uma sessão Blazor já aberta. Em ambiente de teste, confirmar o emissor publicado e verificar que, após expirar a autenticação, o circuito fecha e o acesso exige autenticação válida.

#### 11. Garantir um saldo por dia e uma configuração por utilizador

**Problema.** A interface e o [serviço de saldos](../MoneyManager/Data/Services/Balance/BalanceService.cs) impediam criar saldos em dias diferentes do mesmo mês. Consultar antes de inserir também permitia corridas entre pedidos. Na auditoria, 12 primeiros acessos ao [serviço de configuração](../MoneyManager/Data/Services/Configuration/ConfigurationService.cs) criaram 9 configurações.

**Implementado, em revisão.** A aplicação consulta o dia civil na base antes de inserir e preserva a data nas edições. Admite vários dias por mês. Os [índices únicos](DECISIONS.md) protegem as novas gravações concorrentes. Guardar a configuração com outro identificador é recusado.

**Regressão local.** No MongoDB com dados sintéticos, 12 pedidos concorrentes para o mesmo dia produziram um saldo, 12 dias diferentes de março de 2031 produziram 12 saldos adicionais e 12 primeiros acessos devolveram a mesma configuração. Passaram horas diferentes, offsets +14 e −10, mudança de ano, segundo utilizador, datas antigas, recusa de alteração da data e demonstração. O programa temporário emitiu CS1701 na referência LINQ do driver.

**Validação manual pendente.** Em dois separadores de teste, criar o mesmo dia e verificar o aviso no segundo. Criar outro dia do mesmo mês e confirmar ambas as datas após recarregar. Preparar dois saldos antigos no mesmo dia e duas configurações para a mesma conta. Confirmar os avisos e que a criação de uma folha não escolhe configurações ambíguas. Não foram consultados dados reais.

#### 12. Impedir que gravações antigas substituam alterações recentes

**Problema.** Guardar uma lista inteira podia substituir alterações feitas noutra sessão, mesmo em registos que o utilizador não editou. Para o mesmo saldo, a auditoria reproduziu duas gravações sucessivas de cópias antigas sem aviso.

**12.1 — Concluído (`e7df8a2`).** Cada página compara os valores atuais com uma [cópia em memória](../MoneyManager/Shared/EditSnapshot.cs) dos dados carregados. Contas, categorias, vendedores, saldos, configurações, subscrições, investimentos e folhas mensais só enviam documentos novos ou alterados. Alterações em listas internas contam como alterações do documento. A passagem do tempo não conta como edição de uma subscrição. Sem novos campos ou índices.

**Verificação local.** No MongoDB local, com dados sintéticos e os métodos das sete páginas executados num simulador Blazor, guardar sem alterações gerou zero escritas. Entre 100 contas, alterar um nome gerou uma escrita. Repor o nome antes de gravar gerou zero. Duas sessões gravaram contas diferentes e ambas as alterações permaneceram. Também passaram a criação de uma subscrição, alterações em dados internos e a gravação repetida sem alterações.

**Regressão manual.** Abrir duas sessões antes de editar. Alterar contas distintas, gravar ambas e recarregar. Repetir com saldos de dias diferentes. Alterar apenas uma subscrição e confirmar que os valores da configuração permanecem intactos. Verificar no navegador que as folhas sem alterações mantêm a revisão.

**12.2 e 12.3 — Adiados por decisão do utilizador.** Retomar o controlo de versão e o tratamento de conflitos se a edição simultânea do mesmo registo se tornar frequente. A prioridade seguinte é o ponto 13. Duas sessões ainda podem substituir alterações ao mesmo registo nos serviços sem controlo de versão. Validar proprietário e versão ao editar e eliminar, verificar o resultado e preservar alterações locais em caso de conflito. Identificar os itens em falta quando uma gravação em lote falhar. A [configuração e as subscrições](../MoneyManager/Pages/Configuration/ConfigurationView.razor) continuam a ser gravadas em passos independentes.

#### 13. Validar dados antes da gravação e alinhar o calendário

**Implementado, em revisão.** A auditoria reproduziu nomes vazios na edição, subscrições inválidas, movimentos fora do mês e divergência entre estado e cobrança no dia de fim.

- **13.1.** Os serviços de contas, categorias, vendedores, investimentos e subscrições [validam o nome](../MoneyManager/Shared/EntryValidation.cs) na criação e edição. Rejeitam nomes vazios ou só com espaços.
- **13.2.** As subscrições exigem intervalo positivo e data de renovação. Se início e fim estiverem preenchidos, o fim pode coincidir com o início ou ser posterior. A página verifica as subscrições editadas antes de gravar a configuração.
- **13.3.** A [folha mensal](../MoneyManager/Data/Models/MonthSheetModel.cs) usa o dia de hoje no mês e ano da folha, limitado ao último dia existente. A aplicação valida as datas das receitas e despesas na criação e edição. O [seletor](../MoneyManager/Shared/Components/InputDateComponent.razor) recalcula os limites quando o mês muda.
- **13.4.** A [subscrição](../MoneyManager/Data/Models/Subscriptions/SubscriptionModel.cs) só aparece terminada no dia seguinte ao fim, segundo a data civil do servidor, em linha com o [calendário de cobranças](DECISIONS.md).

**Verificação local.** MongoDB com dados fictícios e simulador Blazor. Passaram as recusas na criação e edição, os intervalos −1 e 0, datas invertidas, fim inclusivo, movimentos de outro mês ou ano, correção de uma data, dias 29 a 31 em fevereiro de 2024 e 2025, mudança e remoção dos limites do seletor. Os testes do 12.1 continuaram a passar. Sem migração ou alteração das regras monetárias.

**Validação manual pendente.** Em ambiente de teste, apagar um nome, tentar guardar e corrigir sem perder as restantes edições. Repetir com cada erro de subscrição isoladamente. Abrir uma folha de outro mês, adicionar receita e despesa, confirmar datas e limites e testar a mensagem junto do campo inválido. Numa folha antiga com movimentos fora do mês, corrigir os movimentos antes de guardar. Confirmar o estado de uma subscrição que termina hoje e de outra que terminou ontem.

#### 14. Corrigir a exportação de listas e de folhas vazias

- **14.1 — Fora do âmbito.** A lista mensal e o detalhe mantêm os respetivos exportadores até à reformulação prevista.
- **14.2 — Implementado, em revisão.** O [exportador genérico](../MoneyManager/Shared/Components/Buttons/AutoExportButton.razor) aplica a mesma seleção de colunas ao registo principal e às listas internas. Exclui GUID e proprietário, preservando a referência da transação.
- **14.3 — Implementado, em revisão.** O exportador genérico termina a linha principal antes de escrever as listas. Ao reabrir os livros de teste, a última receita manteve 10 € em vez de ser substituída pelo total de despesas de 5 €. A última transação manteve 20 €. Os totais ficaram na linha principal.
- **14.4 — Implementado, em revisão.** Os dois botões ficam desativados sem registos. A ação termina antes de gerar o livro ou calcular o [nome do ficheiro mensal](../MoneyManager/Shared/Components/Buttons/ExportMonthsheetButton.razor).

**Verificação local.** Renderizar os dois componentes Blazor com zero, um e dois registos. Só ficaram desativados com zero e a chamada direta sem dados não iniciou transferências. Reabrir livros fictícios do detalhe, da lista mensal e dos investimentos e pesquisar em todas as células os GUID, o proprietário e os cabeçalhos internos. Nenhum foi encontrado e a referência da transação foi preservada. Na futura reformulação, validar também a apresentação de objetos relacionados, datas e precisão.

#### 15. Tratar erros, registos inexistentes e informação nos logs

- **15.1 — Implementado, em revisão.** O [serviço](../MoneyManager/Data/Services/Investments/InvestmentService.cs) devolve o mesmo erro para um investimento inexistente ou de outro titular. O [detalhe](../MoneyManager/Pages/Investments/DetailView.razor) verifica o resultado antes de aceder aos dados e apresenta uma mensagem com ligação de regresso à lista.
- **15.2 — Implementado, em revisão.** O endereço usa apenas o identificador. Os favoritos antigos com o nome precisam de ser atualizados a partir da lista.
- **15.3 — Implementado, em revisão.** Os 38 métodos dos oito serviços de dados devolvem [ResponseData](../MoneyManager/Shared/ResponseData.cs). Os serviços validam as operações e verificam as escritas por proprietário. As páginas mostram os erros, avisos e mensagens informativas através de [notificações Radzen](../MoneyManager/Shared/NotificationExtensions.cs) de cinco segundos. A edição mantém-se aberta e os itens já confirmados deixam de estar pendentes. Não há transação entre registos nem controlo adicional de versões.
- **15.4 — Implementado, em revisão.** O [componente de recuperação](../MoneyManager/Shared/Components/PageErrorBoundary.razor) protege o conteúdo do [layout principal](../MoneyManager/Shared/MainLayout.razor). Uma falha inesperada mostra um aviso Radzen de cinco segundos e o botão **Try Again**. O componente regista apenas o tipo de exceção. O botão reconstrói a página sem repetir a ação anterior. Mudar de endereço também permite recuperar. Edições locais não gravadas podem perder-se. Falhas no próprio layout ou na ligação Blazor ficam fora desta proteção.
- **15.5 — Resolvido no 12.1.** A gravação das subscrições deixou de escrever a data de fim na consola.

**Regressão local.** No MongoDB local com duas contas fictícias e renderização Blazor, um identificador inexistente, um investimento alheio e um entretanto eliminado produziram a mesma mensagem e ligação de regresso. Confirmou-se que a rota gerada omite o nome, incluindo barras e caracteres especiais. Validar no navegador a abertura pela lista, a mudança entre investimentos e o regresso após eliminação noutra sessão.

**Regressão do 15.3.** Simulador Blazor e MongoDB local com dados fictícios. Eliminar noutra sessão uma conta e um investimento durante a edição, guardar e confirmar o aviso e a preservação das alterações. Repetir uma gravação parcial de subscrições e confirmar uma única inserção. Simular a base indisponível e confirmar uma mensagem sem detalhes internos. Confirmados os 38 contratos, três erros numa subscrição, avisos e informações sem falha, lista vazia e configuração opcional ausente. Simular falhas nas leituras de contas e subscrições e confirmar que não se cria um saldo ou uma folha incompleta. Validar visualmente o aviso e o fecho manual no navegador. O programa temporário emitiu CS1701 na referência LINQ do driver.

**Regressão do 15.4.** No simulador Blazor, simular uma exceção inesperada no componente e uma falha de JavaScript na transferência de um Excel fictício. Confirmados o aviso, a omissão dos dados da exceção no registo do componente, a disponibilidade do menu de teste, a recuperação manual e a navegação sem repetir a exportação. Uma nova falha manteve o botão disponível. Validar visualmente o menu e o aviso no navegador em ambiente de teste.

### Prioridade média — fiabilidade, desempenho e manutenção

#### 16. Automatizar as verificações da solução

**Adiado por decisão do utilizador.** Retomar pela compilação e auditoria de dependências no GitHub Actions. Avaliar depois os testes de regressão e a proteção da branch.

**Repositório.** Não há fluxos de GitHub Actions versionados. Os ensaios desta auditoria foram temporários. O projeto não tem um projeto de testes por [decisão anterior](DECISIONS.md).

**Aceitação.** Em cada alteração proposta, usar o [SDK definido](../global.json), restaurar, compilar Debug e Release com avisos tratados como erros e auditar dependências transitivas. Tornar repetíveis os ensaios dos pontos 11 a 15 com dados sintéticos e MongoDB isolado, sem segredos de produção. Verificar que uma falha impede a aprovação automática e que os logs não contêm dados privados.

#### 17. Concluir o acesso assíncrono e propagar cancelamento

**Implementado, em revisão.** Os 38 métodos dos oito serviços são assíncronos e aceitam cancelamento. A autenticação aguarda a identidade antes de aceder aos dados, incluindo na demonstração. As nove páginas usam [DataPage](../MoneyManager/Shared/DataPage.cs) para cancelar leituras ao mudar de registo ou sair e impedir gravações simultâneas na mesma página. O cancelamento da navegação não interrompe escritas já iniciadas. A seleção aguarda o callback e os cálculos locais dos gráficos são síncronos.

**Regressão local.** Debug e Release sem avisos. Passaram 98 verificações temporárias com dados fictícios, MongoDB local e simulações de autenticação e latência. Confirmados a espera e o cancelamento durante o login, a recusa de acesso anónimo, o descarte de respostas antigas e a prevenção de uma gravação simultânea. O compilador do programa temporário emitiu CS1701 na referência do driver.

**Validar no navegador.** Com latência em ambiente de teste, alternar rapidamente entre dois investimentos e entre duas folhas. Confirmar que ficam visíveis os dados do último registo e que sair durante uma leitura não gera aviso. Clicar duas vezes em Guardar enquanto a primeira operação está pendente, confirmar uma única escrita por registo alterado e verificar que é possível repetir após uma falha. Repetir com a sessão de demonstração.

#### 18. Corrigir estados da interface, seleção e acessibilidade

**18.1 — Implementado, em revisão.** O [InputSelectComponent](../MoneyManager/Shared/Components/InputSelectComponent.razor) usa `@bind:after` para comunicar a alteração uma vez. Sincroniza a seleção recebida da página, evita repetir a opção selecionada e mantém visível um registo guardado que já não consta da lista.

**Regressão do 18.1.** Passaram 21 verificações no renderizador Blazor com contas, categorias e objetos da tabela. No navegador, mudar de conta com rato e teclado, guardar e reabrir. Adicionar uma categoria à folha e confirmar que o seletor fica vazio e permite escolher a seguinte.

**18.2 — Implementado, em revisão.** Removido o texto de diagnóstico das listas na [tabela dinâmica](../MoneyManager/Shared/Components/Table/AutoTableComponent.razor). No renderizador Blazor, editar uma linha com uma lista e confirmar que o seletor e o valor selecionado continuam visíveis sem o prefixo `A:` nem os nomes técnicos das opções.

**18.3 — Implementado, em revisão.** A [vista de saldos](../MoneyManager/Pages/Balance/SearchView.razor) recalcula as séries por conta após carregar e adicionar saldos, sem nova consulta ao adicionar. O recarregamento após guardar ou eliminar usa o mesmo cálculo. Reproduzidos e corrigidos os dois desvios com um serviço simulado. Para repetir, criar saldos fora de ordem, editar um valor decimal e apagar até ao último saldo. Comparar as datas e os valores das séries com a tabela e confirmar que o gráfico fica sem séries por conta.

**18.4 — Implementado, em revisão.** Os campos têm rótulos associados ou nomes acessíveis. Na tabela, os campos incluem a coluna e a linha. Os botões de ícone identificam a ação. A célula de detalhe mantém o aspeto original e abre com clique ou Enter. A seleção múltipla usa controlos HTML nativos com foco visível.

**Regressão do 18.4.** Chrome com componentes Blazor e dados fictícios, a 375 e 1200 px. Abrir a seleção múltipla com Tab e Enter, selecionar tudo e alternar uma opção com Espaço, clicar no texto de outra opção e confirmar uma alteração por ação. Fechar com Escape e verificar o regresso do foco. Abrir detalhes por teclado e rato. Verificar os nomes dos campos, os botões de eliminação, os identificadores únicos e a largura da página de teste. Validar também nas páginas completas e com leitor de ecrã.

**18.5 — Implementado, em revisão.** A confirmação nativa do navegador em [DataPage](../MoneyManager/Shared/DataPage.cs) identifica o registo antes de eliminar contas, categorias, vendedores, saldos, investimentos ou folhas mensais (lista e detalhe). Remover receitas, despesas ou transações em edição continua sem aviso, pois a remoção só é gravada ao guardar.

**Regressão do 18.5.** Com serviços simulados nos sete pontos de eliminação, cancelar não chamou o serviço e confirmar chamou-o uma vez. No Chrome, editar uma conta fictícia e cancelar a eliminação manteve a linha e a alteração. Confirmar removeu a linha. Repetir em demonstração com o botão de eliminar da lista e do detalhe da mesma folha.

**18.6 — Implementado, em revisão.** O [EditGuard](../MoneyManager/Shared/Components/EditGuard.razor) usa NavigationLock e os valores originais nas oito vistas com edições. Inclui os nomes em preenchimento de novos registos. Escolher uma data de criação ou uma categoria por adicionar, por si só, não altera os dados. O [apoio no navegador](../MoneyManager/wwwroot/EditGuard.js) protege texto e números ainda em foco. O navegador controla a apresentação e o texto do aviso ao fechar ou recarregar. Para mudar de demonstração é preciso guardar ou abandonar primeiro a página com alterações, pois a sessão muda antes do recarregamento.

**Regressão do 18.6.** Chrome com contas fictícias e serviço simulado. Editar e tentar sair, cancelar e confirmar que o valor se mantém. Repetir com um nome novo, uma gravação recusada e ao recarregar antes e depois de sair do campo. Confirmar que guardar, repor o valor original ou apenas entrar em edição permite sair sem aviso. Verificar que a demonstração não muda com alterações pendentes. Testadas também a deteção e a reposição de receitas, transações e subscrições nos modelos das páginas. Validar em telemóvel e confirmar que eliminar uma folha ou investimento não gera um segundo pedido de confirmação.

**Aceitação.** Testar rato, teclado e ecrã estreito. Confirmar que mudar e limpar uma seleção atualiza o modelo uma vez. Dar nome acessível aos botões de ícone, associar rótulos aos campos e indicar carregamento, sucesso e erro. Confirmar eliminações persistentes e avisar antes de abandonar edições. Comparar gráfico e tabela após criar, editar e apagar o último saldo.

#### 19. Medir consultas, índices e volume carregado

**Código.** [MonthSheetService](../MoneyManager/Data/Services/MonthSheetService.cs) carrega documentos completos para a listagem e consulta as datas antigas ao criar. O índice parcial é assegurado por instância do serviço. Os saldos são ordenados em memória. Não há medições de desempenho em produção.

**Aceitação.** Comparar tempo, documentos examinados e volume transferido com 12 e 120 meses fictícios por utilizador. Avaliar projeções, ordenação no servidor, paginação e índices através dos planos de execução. Só adotar alterações com benefício medido. Confirmar que gráficos e exportações continuam a incluir o período pretendido e que o filtro de proprietário se mantém.

#### 20. Reduzir repetição nos serviços e nos componentes genéricos

**Código.** Contas, categorias e vendedores repetem consultas de existência, substituições e mensagens. A tabela cria formulários por célula, usa reflexão e recria adaptadores. [PropertyWrapper](../MoneyManager/Shared/Components/Table/PropertyWrapper.cs) trata listas como `List<object>`, o que não é compatível com todas as listas tipadas.

**Aceitação.** Depois das correções de concorrência e validação, extrair apenas comportamentos comuns já comprovados. Preservar os comentários explicativos e as regras de cada entidade. Medir a renderização antes e depois. Testar listas tipadas, seleção múltipla, enumerações opcionais, datas nulas, valores decimais e remoção de uma linha durante a edição.

### Prioridade baixa — documentação

#### 21. Alinhar o README, a página inicial e o guia de arranque

**Documentação.** O [README](../README.md) e a [página inicial](../MoneyManager/Pages/Index.razor) apresentam como futuras várias funcionalidades já existentes. O [guia de arquitetura](ARCHITECTURE.md) conserva referências à revisão anterior à fase 1.

**Aceitação.** Distinguir funcionalidades disponíveis, limitações e propostas. Documentar o SDK, o runtime, a configuração externa, o MongoDB local e as permissões de índices. Repetir o arranque a partir de uma cópia limpa com dados fictícios e verificar os links. Manter as decisões detalhadas em [DECISIONS.md](DECISIONS.md).

## Como manter este guia atualizado

Ao corrigir um problema, regista o teste que comprova a correção e a revisão correspondente. Atualiza o [mapa](ARCHITECTURE.md) se mudares nomes de coleções ou serviços. Guarda em [DECISIONS.md](DECISIONS.md) as decisões sobre datas, dinheiro e identidade para que a próxima alteração preserve as regras acordadas.
