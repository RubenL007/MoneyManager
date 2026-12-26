# MoneyManager

Referência `d314bdb`. Confirma no código o estado atual. O README inclui funcionalidades já implementadas.

Monólito Blazor Server (.NET 6), Radzen, Bootstrap, MongoDB e ClosedXML. Em `MoneyManager/`, `Program.cs` configura Microsoft Identity, serviços Scoped e cliente MongoDB Singleton. `Pages/` usa `Data/Interface`, `Data/Models` e `Data/Services`.

Cada folha mensal combina receitas, despesas por categoria, estimativas e subscrições por utilizador. Ao alterar datas, configurações, categorias ou subscrições, valida primeiro a criação de uma folha e os totais. Segue `Pages/MonthSheet/SearchView.razor` → `Data/Services/MonthSheetService.cs` → coleção `MonthsSheets` (grafia real).

Compilação na raiz após restauro — `dotnet build MoneyManager.sln --no-restore`. Referência histórica de 0 erros e 4 avisos, incluindo NU1902 e CS4014. Execução e isolamento por validar.

Consulta conforme a tarefa

- [Ambiente, comandos, mapa de código e coleções](docs/ARCHITECTURE.md)
- [Fluxo mensal, regressões, riscos e prioridades](docs/MAINTENANCE.md)
- [Decisões e validação manual](docs/DECISIONS.md)
