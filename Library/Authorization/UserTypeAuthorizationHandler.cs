using Library.Models.Enums;
using Microsoft.AspNetCore.Authorization;

namespace Library.Authorization;

/// <summary>
/// Authorization handler that validates user type requirements.
/// </summary>
public class UserTypeAuthorizationHandler : AuthorizationHandler<UserTypeRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        UserTypeRequirement requirement)
    {
        // Get UserType claim from the token
        var userTypeClaim = context.User.FindFirst(AuthorizationConstants.USERTYPE_NAME);

        if (userTypeClaim == null)
        {
            return Task.CompletedTask;
        }

        // Parse the UserType from the claim
        if (Enum.TryParse<UserType>(userTypeClaim.Value, out var userType))
        {
            // Check if the user's type matches any of the required types
            if (requirement.RequiredUserTypes.Contains(userType))
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}
