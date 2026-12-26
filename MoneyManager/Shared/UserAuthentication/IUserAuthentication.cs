namespace MoneyManager.Shared.UserAuthentication
{
    public interface IUserAuthentication
    {
        string GetCurrentUserId();
        Task<string> GetCurrentUserIdAsync();
    }
}
