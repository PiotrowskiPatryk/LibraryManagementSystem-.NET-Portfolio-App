using Library.DTOs;
using Library.Models.Enums;

namespace Library.Services;

public interface IUserManagementService
{
    Task<IEnumerable<UserDto>> GetAllUsersAsync(CancellationToken cancellationToken = default);
    Task<UserDto?> GetUserByIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<UserDto>> GetUsersByTypeAsync(UserType userType, CancellationToken cancellationToken = default);
    Task<UserDto?> UpdateUserRoleAsync(string userId, UserType newUserType, CancellationToken cancellationToken = default);
    Task<UserDto> CreateLibrarianAsync(CreateLibrarianDto createLibrarianDto, CancellationToken cancellationToken = default);
    Task<bool> DeleteUserAsync(string userId, CancellationToken cancellationToken = default);

    // Soft delete methods
    Task<UserDto> SoftDeleteUserAsync(string userId, string reason, CancellationToken cancellationToken = default);
    Task<UserDto> RestoreUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<UserDto>> GetDeletedUsersAsync(CancellationToken cancellationToken = default);
}
