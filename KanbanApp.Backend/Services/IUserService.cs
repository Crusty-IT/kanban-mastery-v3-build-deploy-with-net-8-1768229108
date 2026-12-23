namespace KanbanApp.Backend.Services;

public interface IUserService
{
    Task<UserProfileDto?> GetUserProfileAsync(string userId);
    Task<UserProfileDto?> UpdateBioAsync(string userId, string? bio);
    Task<UserProfileDto?> UpdateAvatarAsync(string userId, IFormFile image);
    Task<bool> DeleteAccountAsync(string userId);
}

public record UserProfileDto(string Id, string? UserName, string? Email, string? Bio, string? ProfilePictureUrl);
