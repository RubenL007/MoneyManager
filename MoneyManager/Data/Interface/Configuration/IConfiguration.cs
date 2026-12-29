using MoneyManager.Data.Models.Configuration;
using MoneyManager.Shared;

namespace MoneyManager.Data.Interface.Configuration
{
    public interface IConfiguration
    {
        Task<ResponseData> UpdateConfigurationAsync(ConfigurationModel configuration, CancellationToken cancellationToken = default);
        Task<ResponseData<ConfigurationModel>> GetConfigurationAsync(CancellationToken cancellationToken = default);
        Task<ResponseData<ConfigurationModel?>> FindConfigurationAsync(CancellationToken cancellationToken = default);
    }
}
