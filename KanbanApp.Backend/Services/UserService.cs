namespace KanbanApp.Backend.Services;

using Data;
using Models;
using Microsoft.EntityFrameworkCore;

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

    public async Task<bool> DeleteAccountAsync(string userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return false;

        var projects = await _context.Projects.Where(p => p.OwnerId == userId).ToListAsync();
        var boards = await _context.Boards
            .Where(b => b.ProjectId == null
                ? b.BoardMembers.Any(m => m.UserId == userId && m.Role == BoardRole.Owner)
                : b.Project!.OwnerId == userId)
            .ToListAsync();
        var boardIds = boards.Select(b => b.Id).ToList();
        var cardImageUrls = await _context.CardImages
            .Where(i => boardIds.Contains(i.Card.Column.BoardId))
            .Select(i => i.Url)
            .ToListAsync();

        var assignedCards = await _context.Cards
            .Where(c => c.AssignedToUserId == userId && !boardIds.Contains(c.Column.BoardId))
            .ToListAsync();
        assignedCards.ForEach(c => c.AssignedToUserId = null);
        var uploadedImages = await _context.CardImages
            .Where(i => i.UploadedByUserId == userId && !boardIds.Contains(i.Card.Column.BoardId))
            .ToListAsync();
        uploadedImages.ForEach(i => i.UploadedByUserId = string.Empty);
        var sentNotifications = await _context.Notifications
            .Where(n => n.Message.EndsWith($" by {user.UserName}."))
            .ToListAsync();

        _context.Notifications.RemoveRange(sentNotifications);
        _context.Boards.RemoveRange(boards);
        _context.Projects.RemoveRange(projects);
        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        _images.Delete([
            user.ProfilePictureUrl,
            .. projects.Select(p => p.CoverImageUrl),
            .. boards.Select(b => b.CoverImageUrl),
            .. cardImageUrls
        ]);
        return true;
    }

    private static UserProfileDto ToProfile(ApplicationUser user)
        => new(user.Id, user.UserName, user.Email, user.Bio, user.ProfilePictureUrl);
}
