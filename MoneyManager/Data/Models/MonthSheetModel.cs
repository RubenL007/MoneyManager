
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;
using MoneyManager.Shared;

namespace MoneyManager.Data.Models
{
    public class MonthSheetModel : Tenantable
    {
        [BsonGuidRepresentation(GuidRepresentation.Standard)]
        public Guid Id { get; set; } = Guid.NewGuid();

        public DateTimeOffset Date { get; set; } = DateTime.Now;
        //Because Radzen charts don't support DateTimeOffset, this way I can bind a property
        public DateTime ChartDate => Date.DateTime;

        [BsonElement]
        internal int Period => Date.Year * 100 + Date.Month;

        [BsonElement]
        internal long? Revision { get; set; }

        internal MonthSheetModel NextRevision(string userId)
        {
            var copy = (MonthSheetModel)MemberwiseClone();
            copy.UserId = userId;
            copy.Revision = (Revision ?? 0) + 1;
            return copy;
        }

        public List<CategoryModel> Categories { get; set; } = new();

        public List<EarningModel> Earnings { get; set; } = new();

        public decimal TotalSpent => Categories.Sum(c => c.TotalSpent);
        public decimal EstimatedSpent { get; set; } = 0;
        public decimal Earned => Earnings.Sum(e => e.Value);
        public decimal EstimatedEarned { get; set; } = 0;
        public decimal Balance => Earned - TotalSpent;
        public decimal EstimatedBalance => EstimatedEarned - EstimatedSpent;
    }
}
