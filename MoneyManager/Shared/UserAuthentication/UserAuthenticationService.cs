using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace MoneyManager.Shared.UserAuthentication
{
    public class UserAuthenticationService : IUserAuthentication
    {
        private readonly AuthenticationStateProvider _authenticationStateAsync;

        public UserAuthenticationService(AuthenticationStateProvider authenticationStateAsync)
        {
            this._authenticationStateAsync = authenticationStateAsync;
        }

        public async Task<string> GetCurrentUserIdAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var state = await _authenticationStateAsync.GetAuthenticationStateAsync().WaitAsync(cancellationToken);
            return RequireUserId(state.User);
        }

        private static string RequireUserId(ClaimsPrincipal user)
        {
            var identity = user.Identity as ClaimsIdentity;
            if (identity?.IsAuthenticated != true)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }

            var userId = identity.FindFirst("oid")?.Value
                         ?? identity.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return !string.IsNullOrWhiteSpace(userId)
                ? userId
                : throw new UnauthorizedAccessException("A user identifier is required.");
        }
    }
}
