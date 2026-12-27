using MoneyManager.Data.Models.Configuration;

namespace MoneyManager.Data.Interface.Configuration
{
    public interface IConfiguration
    {
        Task<bool> UpdateConfigurationAsync(ConfigurationModel configuration, CancellationToken cancellationToken = default);
        Task<ConfigurationModel> GetConfigurationAsync(CancellationToken cancellationToken = default);
        Task<ConfigurationModel?> FindConfigurationAsync(CancellationToken cancellationToken = default);
    }
}
