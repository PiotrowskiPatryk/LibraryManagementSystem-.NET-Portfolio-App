using Library.Models.Enums;
using Microsoft.AspNetCore.Authorization;

namespace Library.Authorization;

/// <summary>
/// Authorization requirement that checks if the user has a specific UserType.
/// </summary>
public class UserTypeRequirement(params UserType[] requiredUserTypes) : IAuthorizationRequirement
{
    /// <summary>
    /// The required user types for authorization.
    /// </summary>
    public UserType[] RequiredUserTypes { get; } = requiredUserTypes;
}
