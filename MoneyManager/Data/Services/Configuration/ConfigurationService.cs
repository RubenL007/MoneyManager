using MoneyManager.Data.Models.Configuration;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;
using IConfiguration = MoneyManager.Data.Interface.Configuration.IConfiguration;

namespace MoneyManager.Data.Services.Configuration
{
    public class ConfigurationService : IConfiguration
    {
        private readonly IMongoCollection<ConfigurationModel> _configurationsCollection;
        private readonly IUserAuthentication _userAuthentication;

        public ConfigurationService(IMongoDatabase database, IUserAuthentication userAuthentication)
        {
            _configurationsCollection = database.GetCollection<ConfigurationModel>("Configurations");

            _userAuthentication = userAuthentication;
        }

        internal static Task CreateOwnerIndexAsync(IMongoCollection<ConfigurationModel> configurations, CancellationToken cancellationToken)
        {
            var keys = Builders<ConfigurationModel>.IndexKeys.Ascending(c => c.UserId);
            var options = new CreateIndexOptions { Name = "UniqueUser", Unique = true };
            return configurations.Indexes.CreateOneAsync(new CreateIndexModel<ConfigurationModel>(keys, options),
                cancellationToken: cancellationToken);
        }

        public async Task<bool> UpdateConfigurationAsync(ConfigurationModel configuration, CancellationToken cancellationToken = default)
        {
            var userId = await _userAuthentication.GetCurrentUserIdAsync();
            var existing = await FindForOwnerAsync(userId, cancellationToken);
            if (existing?.Id != configuration.Id) return false;

            configuration.UserId = userId;
            var result = await _configurationsCollection.ReplaceOneAsync(
                c => c.UserId == userId && c.Id == configuration.Id, configuration, cancellationToken: cancellationToken);
            return result.MatchedCount == 1;
        }

        private async Task<ConfigurationModel?> FindForOwnerAsync(string userId, CancellationToken cancellationToken)
        {
            var matches = await _configurationsCollection.Find(c => c.UserId == userId)
                .Limit(2).ToListAsync(cancellationToken);
            if (matches.Count > 1) throw new ConfigurationConflictException();
            return matches.SingleOrDefault();
        }

        public async Task<ConfigurationModel?> FindConfigurationAsync(CancellationToken cancellationToken = default) =>
            await FindForOwnerAsync(await _userAuthentication.GetCurrentUserIdAsync(), cancellationToken);

        public async Task<ConfigurationModel> GetConfigurationAsync(CancellationToken cancellationToken = default)
        {
            var userId = await _userAuthentication.GetCurrentUserIdAsync();
            var existing = await FindForOwnerAsync(userId, cancellationToken);
            if (existing is not null) return existing;

            try
            {
                await CreateOwnerIndexAsync(_configurationsCollection, cancellationToken);
            }
            catch (MongoCommandException ex) when (ex.Code == 11000)
            {
                throw new ConfigurationConflictException();
            }

            var configuration = new ConfigurationModel { UserId = userId };
            try
            {
                await _configurationsCollection.InsertOneAsync(configuration, cancellationToken: cancellationToken);
                return configuration;
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                // A concurrent first visit may have inserted the configuration.
                var winner = await FindForOwnerAsync(userId, cancellationToken);
                if (winner is null) throw;
                return winner;
            }
        }
    }

    public sealed class ConfigurationConflictException() : InvalidOperationException(
        "Duplicate configurations require manual review. No configuration was selected.");
}
