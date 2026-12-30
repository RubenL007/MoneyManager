using MoneyManager.Data.Models.Configuration;
using MoneyManager.Shared.UserAuthentication;
using MongoDB.Driver;
using IConfiguration = MoneyManager.Data.Interface.Configuration.IConfiguration;
using MoneyManager.Shared;

namespace MoneyManager.Data.Services.Configuration
{
    public class ConfigurationService : IConfiguration
    {
        private readonly IMongoCollection<ConfigurationModel> _configurationsCollection;
        private readonly ServiceOperation _operations;
        private readonly IUserAuthentication _userAuthentication;

        public ConfigurationService(IMongoDatabase database, ServiceOperation operations, IUserAuthentication userAuthentication)
        {
            _configurationsCollection = database.GetCollection<ConfigurationModel>("Configurations");

            _operations = operations;
            _userAuthentication = userAuthentication;
        }

        internal static Task CreateOwnerIndexAsync(IMongoCollection<ConfigurationModel> configurations, CancellationToken cancellationToken)
        {
            var keys = Builders<ConfigurationModel>.IndexKeys.Ascending(c => c.UserId);
            var options = new CreateIndexOptions { Name = "UniqueUser", Unique = true };
            return configurations.Indexes.CreateOneAsync(new CreateIndexModel<ConfigurationModel>(keys, options),
                cancellationToken: cancellationToken);
        }

        public Task<ResponseData> UpdateConfigurationAsync(ConfigurationModel configuration, CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var existing = await FindForOwnerAsync(userId, cancellationToken);
                if (existing?.Id != configuration.Id) return ResponseData.Failure("Configuration not found.");

                configuration.UserId = userId;
                var result = await _configurationsCollection.ReplaceOneAsync(
                    c => c.UserId == userId && c.Id == configuration.Id, configuration, cancellationToken: cancellationToken);
                return result.MatchedCount == 1 ? new ResponseData() : ResponseData.Failure("Configuration not found.");
            });

        private async Task<ConfigurationModel?> FindForOwnerAsync(string userId, CancellationToken cancellationToken)
        {
            var matches = await _configurationsCollection.Find(c => c.UserId == userId)
                .Limit(2).ToListAsync(cancellationToken);
            if (matches.Count > 1) throw new ConfigurationConflictException();
            return matches.SingleOrDefault();
        }

        public Task<ResponseData<ConfigurationModel?>> FindConfigurationAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<ConfigurationModel?>>(async () =>
            {
                var data = await FindForOwnerAsync(await _userAuthentication.GetCurrentUserIdAsync(cancellationToken), cancellationToken);
                return new ResponseData<ConfigurationModel?> { Data = data };
            });

        public Task<ResponseData<ConfigurationModel>> GetConfigurationAsync(CancellationToken cancellationToken = default) =>
            _operations.RunAsync<ResponseData<ConfigurationModel>>(async () =>
            {
                var userId = await _userAuthentication.GetCurrentUserIdAsync(cancellationToken);
                var existing = await FindForOwnerAsync(userId, cancellationToken);
                if (existing is not null) return new ResponseData<ConfigurationModel> { Data = existing };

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
                    return new ResponseData<ConfigurationModel> { Data = configuration };
                }
                catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
                {
                    // A concurrent first visit may have inserted the configuration.
                    var winner = await FindForOwnerAsync(userId, cancellationToken);
                    if (winner is null) throw;
                    return new ResponseData<ConfigurationModel> { Data = winner };
                }
            });
    }

    public sealed class ConfigurationConflictException() : InvalidOperationException(
        "Duplicate configurations require manual review. No configuration was selected.");
}
