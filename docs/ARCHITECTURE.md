# MoneyManager — ambiente e arquitetura (d314bdb)

Antes de retomar, compara a revisão atual com a de referência e confirma os problemas em aberto.

## Como retomar o projeto

O MoneyManager organiza receitas e despesas por folha mensal e por utilizador. A criação da folha combina estimativas, categorias predefinidas e cobranças recorrentes. **Começa por testar a criação de uma folha mensal** se alterares datas, configurações, categorias ou subscrições. Uma alteração num destes módulos pode modificar os totais de outro.

Na raiz do repositório, executa em PowerShell os comandos seguintes.

```powershell
git status --short
git diff --stat d314bdb HEAD
dotnet --list-sdks
dotnet --list-runtimes
dotnet restore MoneyManager.sln
dotnet build MoneyManager.sln --no-restore
```

Para executar localmente, confirma primeiro que [Program.cs](../MoneyManager/Program.cs) aponta para recursos de desenvolvimento. O carregamento predefinido do ASP.NET Core aceita configuração externa sem `appsettings.json`. As variáveis de ambiente prevalecem sobre os ficheiros JSON. Define `AzureAd__Authority` (HTTPS), `AzureAd__ClientId` (GUID), `MongoDB__ConnectionString` e `MongoDB__DatabaseName` (com espaço para o sufixo `_Demo`). Conserva as opções adicionais exigidas pelo registo da aplicação, incluindo o caminho de retorno e credenciais quando aplicável. A validação local de formato não verifica as permissões nem a conectividade. Mantém credenciais fora do repositório e usa dados fictícios nos testes.

```powershell
dotnet run --project MoneyManager/MoneyManager.csproj
```

**Validação já realizada.** Com o SDK 11.0.100 e o runtime ASP.NET Core 10.0.15, Debug e Release compilaram com 0 erros e 0 avisos. Em desenvolvimento com configuração fictícia, os scripts do Blazor e do Radzen responderam com HTTP 200. Não foram encontrados projetos de testes. A execução da interface, os dados e índices do MongoDB, a configuração no Azure e o isolamento entre utilizadores ficaram por validar. O [README](../README.md) descreve o alojamento e o plano de funcionalidades, mas algumas já estão implementadas.

O alvo `CopyBootstrapStyles` copia o CSS e o mapa do pacote NuGet Bootstrap para `wwwroot/css/vendor/bootstrap/` durante a compilação. Esta pasta é ignorada pelo Git. Para validar uma atualização, publicar numa pasta vazia, confirmar que existe um único `bootstrap.min.css` e comparar o seu conteúdo com o do pacote. Verificar no navegador se a página principal e a página de erro carregam o CSS atualizado após uma nova compilação com a cache ativa.

## Mapa do código

| Se precisas de alterar | Começa por consultar |
| --- | --- |
| Framework e versões dos pacotes | [MoneyManager.csproj](../MoneyManager/MoneyManager.csproj) |
| Autenticação, autorização e injeção de dependências | [Program.cs](../MoneyManager/Program.cs) |
| Identidade do utilizador | [UserAuthenticationService.cs](../MoneyManager/Shared/UserAuthentication/UserAuthenticationService.cs) |
| Listagem e edição de folhas | [SearchView.razor](../MoneyManager/Pages/MonthSheet/SearchView.razor) e [DetailView.razor](../MoneyManager/Pages/MonthSheet/DetailView.razor) |
| Criação da folha e regras de recorrência | [MonthSheetService.cs](../MoneyManager/Data/Services/MonthSheetService.cs) |
| Valores iniciais da folha | [ConfigurationService.cs](../MoneyManager/Data/Services/Configuration/ConfigurationService.cs) |
| Datas e estado de uma subscrição | [SubscriptionModel.cs](../MoneyManager/Data/Models/Subscriptions/SubscriptionModel.cs) |
| Contratos, modelos e persistência | [Interface](../MoneyManager/Data/Interface), [Models](../MoneyManager/Data/Models) e [Services](../MoneyManager/Data/Services) |

A aplicação é um monólito Blazor Server em .NET 10 com Radzen e Bootstrap. Os serviços de negócio têm duração `Scoped`. O cliente MongoDB é um `Singleton`. Os serviços consultam diretamente as coleções do MongoDB. O projeto também inclui ClosedXML para Excel.

As coleções referidas no código são `Accounts`, `Balances`, `Categories`, `Configurations`, `Investments`, `MonthsSheets`, `Sellers` e `Subscriptions`. Atenção à grafia **`MonthsSheets`** ao consultar documentos ou preparar índices.
