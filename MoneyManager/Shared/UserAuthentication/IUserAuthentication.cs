namespace MoneyManager.Shared.UserAuthentication
{
    public interface IUserAuthentication
    {
        Task<string> GetCurrentUserIdAsync(CancellationToken cancellationToken = default);
    }
}
