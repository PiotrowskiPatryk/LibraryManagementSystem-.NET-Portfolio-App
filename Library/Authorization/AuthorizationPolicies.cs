using Library.Models.Enums;

namespace Library.Authorization;

/// <summary>
/// Constants for authorization policy names.
/// </summary>
public static class AuthorizationPolicies
{
    /// <summary>
    /// Policy that requires User role or higher.
    /// </summary>
    public const string RequireUser = "RequireUser";

    /// <summary>
    /// Policy that requires Librarian role or higher.
    /// </summary>
    public const string RequireLibrarian = "RequireLibrarian";

    /// <summary>
    /// Policy that requires Admin role.
    /// </summary>
    public const string RequireAdmin = "RequireAdmin";

    public static void ApplyPolicy(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddAuthorization(options =>
        {
            // Policy for User role and above (User, Librarian, Admin)
            options.AddPolicy(RequireUser, policy =>
                policy.Requirements.Add(new UserTypeRequirement(UserType.User, UserType.Librarian, UserType.Admin)));

            // Policy for Librarian role and above (Librarian, Admin)
            options.AddPolicy(RequireLibrarian, policy =>
                policy.Requirements.Add(new UserTypeRequirement(UserType.Librarian, UserType.Admin)));

            // Policy for Admin role only
            options.AddPolicy(RequireAdmin, policy =>
                policy.Requirements.Add(new UserTypeRequirement(UserType.Admin)));
        });
    }
}
