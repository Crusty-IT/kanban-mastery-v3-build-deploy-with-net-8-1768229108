namespace KanbanApp.Backend.Services;

using Data;
using Models;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;
    private readonly ImageStorage _images;

    public UserService(ApplicationDbContext context, ImageStorage images)
    {
        _context = context;
        _images = images;
    }

    public async Task<UserProfileDto?> GetUserProfileAsync(string userId)
    {
        var user = await _context.Users.FindAsync(userId);
        return user == null ? null : ToProfile(user);
    }

    public async Task<UserProfileDto?> UpdateBioAsync(string userId, string? bio)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return null;

        user.Bio = bio;
        await _context.SaveChangesAsync();
        return ToProfile(user);
    }

    public async Task<UserProfileDto?> UpdateAvatarAsync(string userId, IFormFile image)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return null;

        var previousUrl = user.ProfilePictureUrl;
        user.ProfilePictureUrl = await _images.SaveAsync(image, "avatars", userId);
        await _context.SaveChangesAsync();

        if (previousUrl != user.ProfilePictureUrl) _images.Delete(previousUrl);
        return ToProfile(user);
    }

    private static UserProfileDto ToProfile(ApplicationUser user)
        => new(user.Id, user.UserName, user.Email, user.Bio, user.ProfilePictureUrl);
}
