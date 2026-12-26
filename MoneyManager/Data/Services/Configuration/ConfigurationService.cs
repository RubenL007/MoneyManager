using Microsoft.Extensions.Options;
using MoneyManager.Data.Models.Configuration;
using MoneyManager.Shared.UserAuthentication;
using MoneyManager.Shared;
using MongoDB.Driver;
using IConfiguration = MoneyManager.Data.Interface.Configuration.IConfiguration;

namespace MoneyManager.Data.Services.Configuration
{
    public class ConfigurationService : IConfiguration
    {
        private readonly IMongoCollection<ConfigurationModel> _configurationsCollection;
        private readonly IUserAuthentication _userAuthentication;

        public ConfigurationService(IMongoClient mongoClient, IOptions<MongoDbSettings> settings, IUserAuthentication userAuthentication)
        {
            var database = mongoClient.GetDatabase(settings.Value.DatabaseName);
            _configurationsCollection = database.GetCollection<ConfigurationModel>("Configurations");

            _userAuthentication = userAuthentication;
        }

        #region UpdateConfiguration(ConfigurationModel configuration)
        public string UpdateConfiguration(ConfigurationModel configuration)
        {
            var userId = _userAuthentication.GetCurrentUserId();

            configuration.UserId = userId;
            if (_configurationsCollection.Find(a => a.UserId == userId
                                         && a.Id == configuration.Id).Any())
            {
                _configurationsCollection.ReplaceOne(a => a.UserId == userId
                                               && a.Id == configuration.Id, configuration);
                return "Configuration updated sucessfully.";
            }
            else
            {
                _configurationsCollection.InsertOne(configuration);

                return "Configuration created with success.";
            }
        }
        #endregion

        public async Task<ConfigurationModel?> FindConfigurationAsync(CancellationToken cancellationToken = default)
        {
            var userId = await _userAuthentication.GetCurrentUserIdAsync();
            return await _configurationsCollection.Find(c => c.UserId == userId).FirstOrDefaultAsync(cancellationToken);
        }

        #region ConfigurationModel GetConfiguration()
        public ConfigurationModel GetConfiguration()
        {
            var userId = _userAuthentication.GetCurrentUserId();
            var response = _configurationsCollection.Find(a => a.UserId == userId).FirstOrDefault();
            if (response == null)
            {
                UpdateConfiguration(new());
                response = _configurationsCollection.Find(a => a.UserId == userId).FirstOrDefault();
                return response;
            }
            else
            {
                return response;
            }
        }
        #endregion
    }
}
