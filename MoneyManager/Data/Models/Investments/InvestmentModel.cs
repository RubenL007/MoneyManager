using MoneyManager.Data.Models.Investment;
using MoneyManager.Shared;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MoneyManager.Data.Models.Investments
{
    public class InvestmentModel : Tenantable
    {
        [BsonGuidRepresentation(GuidRepresentation.Standard)]
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Name { get; set; } = string.Empty;
        public AccountModel Account { get; set; } = new();
        public InvestmentTypeEnum? InvestmentType { get; set; } = null!;
        public List<TransactionModel> Transactions { get; set; } = new();

        public decimal TotalInvested => Transactions.Where(t => t.IsBuyOperation).Sum(t => t.Money);
        public decimal TotalSold => Transactions.Where(t => !t.IsBuyOperation).Sum(t => t.Money);
        public decimal CurrentBalance => TotalInvested - TotalSold;

        public decimal TotalTaxPayed => Transactions.Sum(t => t.TransactionTax);

        public decimal TotalUnitsBought => Transactions.Where(t => t.IsBuyOperation).Sum(t => t.TransactionedUnits);
        public decimal TotalUnitsSold => Transactions.Where(t => !t.IsBuyOperation).Sum(t => t.TransactionedUnits);
        public decimal CurrentUnitsBalance => TotalUnitsBought - TotalUnitsSold;
        //public decimal AverageUnitPrice => {
        //    Transactions.Where(t => t.IsBuyOperation).Sum;
        //    ]
        //TODO
    }
}
