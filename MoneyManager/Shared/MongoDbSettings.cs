namespace MoneyManager.Shared
{
    public class MongoDbSettings
    {
        public string ConnectionString { get; set; } = string.Empty;
        public string DatabaseName { get; set; } = string.Empty;

        internal bool HasValidConnectionString()
        {
            if (string.IsNullOrWhiteSpace(ConnectionString)) return false;
            try
            {
                _ = new MongoDB.Driver.MongoUrl(ConnectionString);
                return true;
            }
            catch (Exception ex) when (ex is MongoDB.Driver.MongoConfigurationException or FormatException or ArgumentException)
            {
                // Parsing errors may include credentials. Only return the validation result.
                return false;
            }
        }

        internal string DemoDatabaseName => DatabaseName + "_Demo";

        internal bool HasValidDatabaseName() =>
            !string.IsNullOrWhiteSpace(DatabaseName)
            && DatabaseName.IndexOfAny("\\/.\"$*<>:|? \0".ToCharArray()) < 0
            && System.Text.Encoding.UTF8.GetByteCount(DemoDatabaseName) < 64;
    }
}
