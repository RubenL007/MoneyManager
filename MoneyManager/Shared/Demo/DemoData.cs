using MoneyManager.Data.Models;
using MoneyManager.Data.Models.Balance;
using MoneyManager.Data.Models.Configuration;
using MoneyManager.Data.Models.Subscriptions;
using MoneyManager.Data.Services;
using MoneyManager.Data.Services.Configuration;
using MongoDB.Driver;

namespace MoneyManager.Shared.Demo;

internal sealed class DemoData
{
    internal static readonly string[] Collections =
        ["Accounts", "Sellers", "Categories", "Configurations", "Subscriptions", "MonthsSheets", "Balances", "Investments"];

    private readonly List<AccountModel> Accounts = new()
    {
        new AccountModel () { Name = "Revolut" },
        new AccountModel () { Name = "Santander" },
        new AccountModel () { Name = "CGD" },
    };

    private readonly List<SellerModel> Sellers = new()
    {
        new SellerModel() { Name = "Spotify" },
        new SellerModel() { Name = "Trofa Saúde" },
        new SellerModel() { Name = "Continente" },
        new SellerModel() { Name = "Pingo Doce" },
        new SellerModel() { Name = "Hospital da Luz" },
        new SellerModel() { Name = "Maxmat" },
        new SellerModel() { Name = "Leroy Merlin" },
        new SellerModel() { Name = "Norauto" },
        new SellerModel() { Name = "Autodoc" },
        new SellerModel() { Name = "Fnac" },
        new SellerModel() { Name = "Worten" },
    };

    private readonly List<CategoryModel> Categories = new()
    {
        new CategoryModel() { Name = "Saúde" },
        new CategoryModel() { Name = "Casa" },
        new CategoryModel() { Name = "Carro" },
        new CategoryModel() { Name = "Comida" },
        new CategoryModel() { Name = "Necessidades Básicas" },
    };

    internal async Task SeedAsync(IMongoDatabase database, Guid sessionId)
    {
        var owner = sessionId.ToString("N");
        var now = DateTimeOffset.Now;
        var months = database.GetCollection<MonthSheetModel>("MonthsSheets");
        await MonthSheetService.CreatePeriodIndexAsync(months, CancellationToken.None);

        await BalanceService.CreateDateIndexAsync(database.GetCollection<BalanceModel>("Balances"), CancellationToken.None);
        await ConfigurationService.CreateOwnerIndexAsync(database.GetCollection<ConfigurationModel>("Configurations"), CancellationToken.None);

        async Task InsertAsync<T>(string collection, List<T> documents) where T : Tenantable
        {
            foreach (var item in documents) item.UserId = owner;
            await database.GetCollection<T>(collection).InsertManyAsync(documents);
        }

        await InsertAsync("Accounts", Accounts);
        await InsertAsync("Sellers", Sellers);
        await InsertAsync("Categories", Categories);
        var configuration = new ConfigurationModel
        {
            DefaultEstimatedEarned = 1000,
            DefaultEstimatedSpent = 400,
            DefaultCategories = [Categories[0]]
        };
        await InsertAsync<ConfigurationModel>("Configurations", [configuration]);

        var subscription = new SubscriptionModel()
            {
                EndDate = new DateTimeOffset(2030, 08, 01, 12, 12, 12, 0, TimeSpan.Zero),
                Name = "Spotify Premium",
                RecurringUnit = RecurringUnitEnum.Monthly,
                RecurringInterval = 1,
                RenewalDate = now,
                PaymentAccount = Accounts.First(),
                Seller = Sellers.First(),
                StartDate = now.AddMonths(-1),
                Value = 17.99m,
            };
        await InsertAsync<SubscriptionModel>("Subscriptions", [subscription]);

        var monthSheet1 = new MonthSheetModel()
            {
                Date = now.AddMonths(-3),
                Categories = new()
                {
                   new CategoryModel()
                   {
                       Name = Categories[0].Name,
                       Expenses =
                       {
                           new ExpenseModel()
                           {
                                Account = Accounts[0],
                                BuyDate = now.AddMonths(-3),
                                Name = "Consulta de Rotina",
                                Seller = Sellers[0],
                                Spent = 70
                           }
                       }
                   },
                   new CategoryModel()
                   {
                       Name = Categories[1].Name,
                       Expenses =
                       {
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-3),
                                Name = "Relva sintética para o terraço",
                                Seller = Sellers[5],
                                Spent = 225.90m
                           },
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-3),
                                Name = "Conjunto de sofás de exterior",
                                Seller = Sellers[5],
                                Spent = 399.90m
                           }
                       }
                   },
                   new CategoryModel()
                   {
                       Name = Categories[4].Name,
                       Expenses =
                       {
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-3),
                                Name = "Compras da casa do mês",
                                Seller = Sellers[1],
                                Spent = 315.80m
                           },
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-3),
                                Name = "Águas em promoção",
                                Seller = Sellers[2],
                                Spent = 13.90m
                           },
                       }
                   },
                },
                EstimatedEarned = 1500,
                EstimatedSpent = 700,
                Earnings =
                {
                    new EarningModel()
                    {
                        Account = Accounts[1],
                        Date = now.AddMonths(-3),
                        Name = "Salário",
                        Value = 1500
                    },
                }
            };
        var monthSheet2 = new MonthSheetModel()
            {
                Date = now.AddMonths(-2),
                Categories = new()
                {
                   new CategoryModel()
                   {
                       Name = Categories[0].Name,
                       Expenses =
                       {
                           new ExpenseModel()
                           {
                                Account = Accounts[0],
                                BuyDate = now.AddMonths(-2),
                                Name = "Raio X Perna",
                                Seller = Sellers[3],
                                Spent = 140
                           }
                       }
                   },
                   new CategoryModel()
                   {
                       Name = Categories[1].Name,
                       Expenses =
                       {
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-2),
                                Name = "Luzes solares de exterior",
                                Seller = Sellers[5],
                                Spent = 35.40m
                           }
                       }
                   },
                   new CategoryModel()
                   {
                       Name = Categories[4].Name,
                       Expenses =
                       {
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-2),
                                Name = "Compras da casa do mês",
                                Seller = Sellers[1],
                                Spent = 315.80m
                           },
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-2),
                                Name = "Águas em promoção",
                                Seller = Sellers[2],
                                Spent = 13.90m
                           },
                       }
                   },
                },
                EstimatedEarned = 1500,
                EstimatedSpent = 700,
                Earnings =
                {
                    new EarningModel()
                    {
                        Account = Accounts[1],
                        Date = now.AddMonths(-2),
                        Name = "Salário",
                        Value = 1500
                    },
                    new EarningModel()
                    {
                        Account = Accounts[1],
                        Date = now.AddMonths(-2),
                        Name = "Bónus funcionario do mês",
                        Value = 300
                    }
                }
            };
        var monthSheet3 = new MonthSheetModel()
            {
                Date = now.AddMonths(-1),
                Categories = new()
                {
                   new CategoryModel()
                   {
                       Name = Categories[2].Name,
                       Expenses =
                       {
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-1),
                                Name = "Conjunto jantes cromadas 19'",
                                Seller = Sellers[6],
                                Spent = 699
                           },
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-1),
                                Name = "Conjunto de Penus novos Michelin",
                                Seller = Sellers[6],
                                Spent = 405
                           },
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-1),
                                Name = "Mudança de Óleo e filtros",
                                Seller = Sellers[6],
                                Spent = 120
                           },
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-1),
                                Name = "Substituição do turbo",
                                Seller = Sellers[6],
                                Spent = 599
                           }
                       }
                   },
                   new CategoryModel()
                   {
                       Name = Categories[4].Name,
                       Expenses =
                       {
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now.AddMonths(-1),
                                Name = "Compras da casa do mês",
                                Seller = Sellers[1],
                                Spent = 315
                           }
                       }
                   },
                },
                EstimatedEarned = 1500,
                EstimatedSpent = 700,
                Earnings =
                {
                    new EarningModel()
                    {
                        Account = Accounts[1],
                        Date = now.AddMonths(-1),
                        Name = "Salário",
                        Value = 1500
                    }
                }
            };
        var monthSheet4 = new MonthSheetModel()
            {
                Date = now,
                Categories = new()
                {
                   new CategoryModel()
                   {
                       Name = Categories[4].Name,
                       Expenses =
                       {
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now,
                                Name = "Compras da casa do mês",
                                Seller = Sellers[1],
                                Spent = 315.80m
                           },
                           new ExpenseModel()
                           {
                                Account = Accounts[1],
                                BuyDate = now,
                                Name = "Águas em promoção",
                                Seller = Sellers[2],
                                Spent = 13.90m
                           },
                       }
                   },
                },
                EstimatedEarned = 1500,
                EstimatedSpent = 700,
                Earnings =
                {
                    new EarningModel()
                    {
                        Account = Accounts[1],
                        Date = now,
                        Name = "Salário",
                        Value = 1500
                    },
                }
            };
        var sheets = new[] { monthSheet1, monthSheet2, monthSheet3, monthSheet4 };
        foreach (var sheet in sheets)
        {
            sheet.UserId = owner;
            sheet.Revision = 1;
            MonthSheetService.AddSubscriptionExpenses(sheet, [subscription]);
        }
        await months.InsertManyAsync(sheets);

        BalanceModel Balance(int offset, params decimal[] values) => new()
        {
            Date = BalanceModel.NormalizeDate(now.AddMonths(offset)),
            Accounts = Accounts.Select((account, index) => new AccountModel
            {
                Id = account.Id,
                UserId = owner,
                Name = account.Name,
                Value = values[index]
            }).ToList()
        };

        await InsertAsync<BalanceModel>("Balances",
            [Balance(-2, 500, 100, 50), Balance(-1, 700, 80, 20), Balance(0, 750, 200, 86)]);
    }
}
