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

        public string GetCurrentUserId()
        {
            var state = _authenticationStateAsync.GetAuthenticationStateAsync();
            if (!state.IsCompleted)
            {
                throw new UnauthorizedAccessException("Authentication state is not available.");
            }

            return RequireUserId(state.GetAwaiter().GetResult().User);
        }

        public async Task<string> GetCurrentUserIdAsync()
        {
            var state = await _authenticationStateAsync.GetAuthenticationStateAsync();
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
