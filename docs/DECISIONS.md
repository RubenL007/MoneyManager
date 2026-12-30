# MoneyManager — decisões

## Validação sem projeto de testes

Por decisão do responsável do projeto, usar compilação, verificações existentes e cenários manuais reproduzíveis. Para cada correção, indicar dados fictícios, passos, resultado esperado e resultado observado. Se faltar ambiente, identificar o que ficou por validar. Consultar os [casos de regressão](MAINTENANCE.md).

## Identidade e propriedade dos documentos

Os oito serviços usam a identidade autenticada para filtrar documentos e definir o proprietário nas inserções e substituições. Os serviços aguardam o estado de autenticação antes de consultar ou gravar dados. Cancelar uma leitura pendente interrompe a espera dessa operação e mantém o login em curso. A chave continua a ser `oid` ou, apenas na sua ausência, `NameIdentifier`, na mesma identidade. Um valor vazio ou só com espaços invalida a operação.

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

## Alojamento Blazor

**Manter Blazor Server em .NET 10 nesta fase.** A avaliação de `4d2221e` não identificou uma funcionalidade que exija a migração. Rever a decisão se surgirem páginas que beneficiem de HTML estático ou uma necessidade concreta de escolher a interatividade por página.

| Aspeto | Aplicação atual | Blazor Web App com Interactive Server |
| --- | --- | --- |
| Alojamento | `Program.cs` regista Blazor Server e encaminha para `_Host.cshtml`. `_Layout.cshtml` carrega o tema e os scripts. | Mapear os componentes Razor, transferir a estrutura HTML para `App.razor` e configurar a interatividade em `Routes` e `HeadOutlet`. |
| Interatividade | As folhas, os formulários e os gráficos dependem da ligação ao servidor. | Permite combinar páginas estáticas e interativas. As páginas interativas continuam a depender do circuito no servidor. |
| Custo e risco | Mantém a configuração de autenticação e os recursos já utilizados. | Rever a autenticação em acessos diretos, a navegação, o carregamento de Radzen e a exportação JavaScript. Validar o estado após reconexão. |

A migração por si só não elimina as ligações persistentes das folhas. Não foram medidos ganhos de desempenho. Referência técnica sobre [modos de renderização em .NET 10](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes?view=aspnetcore-10.0).

**Critérios para um futuro protótipo.** Com duas contas fictícias, repetir o início e fim de sessão, o acesso direto e o isolamento. Criar uma folha com receita de 1,005 e despesas de 0,1 e 0,2. Confirmar saldo de 0,705, navegação, gráficos Radzen e exportação Excel após recarregar e após interromper e restabelecer a ligação. Verificar que não há despesas duplicadas nem perda silenciosa de edições. Comparar tempos de abertura com a versão atual nas mesmas condições.

## Seleção do SDK

O [global.json](../global.json) define `11.0.100` como mínimo. Com `latestFeature` e `allowPrerelease: false`, a CLI e o Visual Studio devem selecionar o SDK estável mais recente instalado na série 11.0. A escolha acompanha o ambiente já validado e permite atualizar o SDK sem mudar automaticamente para outra série. O projeto continua a visar `net10.0` e a execução requer o runtime ASP.NET Core 10. Ver [regras do global.json](https://learn.microsoft.com/en-us/dotnet/core/tools/global-json).

Na raiz, comparar `dotnet --list-sdks` com `dotnet --version`. Sem qualquer SDK 11.0 estável compatível, instalar um dessa série. Ter apenas o SDK 10 ou 12 não basta.

- Com apenas o SDK 11.0.101 instalado, a CLI e o MSBuild do Visual Studio selecionaram 11.0.101 na ausência de 11.0.100.
- Num ensaio isolado com o SDK real 11.0.101 e diretórios simulados para 10.0.100, 11.0.100, 11.0.200-preview.1, 11.1.100 e 12.0.100, a CLI selecionou 11.0.101.
- Em cópia limpa da solução com este ficheiro, o restauro e as compilações Debug e Release passaram para `net10.0` na CLI e no MSBuild do Visual Studio. O Visual Studio também recompilou ambas as configurações sem erros nem avisos.

## Demonstração isolada

A [sessão](../MoneyManager/Shared/Demo/DemoSession.cs) escolhe a base antes de carregar as páginas. Os oito serviços partilham essa escolha até ao recarregamento. A demonstração usa a ligação existente e acrescenta `_Demo` ao nome da base. A conta MongoDB precisa de poder criar coleções e índices, ler, escrever e eliminar documentos nessa base. A primeira ativação confirmada cria a base se necessário. Uma falha nunca redireciona a criação de exemplos para a base pessoal.

A aplicação guarda no armazenamento protegido do separador um identificador aleatório associado ao utilizador autenticado, apenas após inserir os exemplos. Repor cria uma sessão nova. Ao repor ou sair, a limpeza abrange apenas os exemplos da sessão anterior. Fechar o separador sem sair ou perder a ligação durante a limpeza pode deixar documentos na base de demonstração. Não existe expiração automática.

## Unicidade de saldos e configurações

Cada utilizador pode guardar um saldo por dia civil. O serviço consulta primeiro as datas do titular no MongoDB, incluindo as representações antigas com hora e desvio originais. Nos novos saldos, incluindo os de demonstração, conserva o dia escolhido e fixa a hora em 00:00 UTC sem converter o instante. O índice único sobre `UserId` e `Date` abrange datas em formato de documento e protege as inserções concorrentes normalizadas. Datas antigas em formato de lista ficam fora do índice. Qualquer outro escritor tem de seguir a mesma normalização. A edição altera apenas as contas.

Nas configurações, o índice único sobre `UserId` abrange toda a coleção. Em acessos simultâneos, o primeiro pedido cria a configuração e os restantes recuperam o mesmo documento.

Se houver configurações duplicadas, o MongoDB recusa a criação do índice e a aplicação bloqueia a criação de novas configurações até à reconciliação. As contas com uma única configuração continuam a poder consultá-la e editá-la. A conta MongoDB precisa de criar índices nas duas coleções, incluindo na demonstração.

Antes da instalação, verificar numa cópia autorizada os grupos com mais de um saldo por proprietário e dia civil ou mais de uma configuração por proprietário. Perante duplicados, preservar uma cópia, comparar contas, valores, estimativas e categorias com o titular e obter autorização para consolidar os dados. Confirmar novamente as contagens e os valores depois da reconciliação. A aplicação não escolhe uma configuração arbitrária nem elimina duplicados automaticamente.

## Respostas dos serviços de dados

Os oito serviços usam [ResponseData](../MoneyManager/Shared/ResponseData.cs) para devolver mensagens sem depender da interface. A variante genérica inclui Data. Success depende apenas de Errors estar vazia. Warnings e InformationMessages são opcionais. A [apresentação](../MoneyManager/Shared/NotificationExtensions.cs) mostra apenas as mensagens recebidas.

Uma pesquisa sem resultados devolve uma lista vazia. FindConfigurationAsync permite ausência de configuração. Uma consulta obrigatória sem registo acessível devolve um erro. A [execução comum](../MoneyManager/Data/Services/ServiceOperation.cs) traduz falhas previstas em mensagens seguras. Cancelamentos e exceções inesperadas propagam-se. O botão Try Again destina-se a falhas inesperadas na página.

## Registo futuro

Para decisões sobre datas, dinheiro, identidade ou arquitetura, indicar a decisão, motivo, consequências, compatibilidade e referência quando disponível.
