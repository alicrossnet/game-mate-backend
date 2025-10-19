using GameMateAPI.Domain.Enums;
using GameMateAPI.Shared.Constants;
using Microsoft.AspNetCore.Authorization;

namespace GameMateAPI.Authorization
{
    public static class AuthorizationPolicies
    {
        public static void AddSystemAuthorizationPolicies(this AuthorizationOptions options)
        {
            options.AddPolicy(PolicyConstants.IsSuperAdmin, policy =>
                policy.RequireRole(Roles.SuperAdmin.ToString()));
        }
    }
}
