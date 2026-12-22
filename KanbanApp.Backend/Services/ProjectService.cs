using KanbanApp.Backend.Data;
using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KanbanApp.Backend.Services;

public class ProjectService : IProjectService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ImageStorage _images;

    public ProjectService(ApplicationDbContext context, UserManager<ApplicationUser> userManager, ImageStorage images)
    {
        _context = context;
        _userManager = userManager;
        _images = images;
    }

    public async Task<List<ProjectDto>> GetAllByUserAsync(string userId)
    {
        var projects = await AccessibleBy(userId).ToListAsync();
        return projects.Select(p => ProjectDto.From(p, userId)).ToList();
    }

    public async Task<ProjectDetailDto?> GetByIdAsync(int projectId, string userId)
    {
        var project = await AccessibleBy(userId)
            .Include(p => p.Boards)
            .FirstOrDefaultAsync(p => p.Id == projectId);
        return project == null ? null : ProjectDetailDto.From(project, userId);
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectDto dto, string userId)
    {
        var project = new Project
        {
            Name = dto.Name,
            Description = dto.Description,
            Color = dto.Color ?? DefaultColors.Accent,
            OwnerId = userId
        };
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();
        return ProjectDto.From(project, userId);
    }

    public async Task<ProjectDto?> UpdateAsync(int projectId, UpdateProjectDto dto, string userId)
    {
        var project = await FindOwnedAsync(projectId, userId);
        if (project == null) return null;

        project.Name = dto.Name;
        project.Description = dto.Description;
        if (dto.Color != null) project.Color = dto.Color;
        await _context.SaveChangesAsync();
        return ProjectDto.From(project, userId);
    }

    public async Task<bool> DeleteAsync(int projectId, string userId)
    {
        var project = await FindOwnedAsync(projectId, userId);
        if (project == null) return false;

        var boards = await _context.Boards.Where(b => b.ProjectId == projectId).ToListAsync();
        var cardImageUrls = await _context.CardImages
            .Where(i => i.Card.Column.Board.ProjectId == projectId)
            .Select(i => i.Url)
            .ToListAsync();

        _context.Boards.RemoveRange(boards);
        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();

        _images.Delete([project.CoverImageUrl, .. boards.Select(b => b.CoverImageUrl), .. cardImageUrls]);
        return true;
    }

    public async Task<CoverDto?> UpdateCoverAsync(int projectId, string userId, IFormFile? image, string? position)
    {
        var project = await FindOwnedAsync(projectId, userId);
        if (project == null) return null;

        var previousUrl = project.CoverImageUrl;
        project.CoverImageUrl = image == null ? null : await _images.SaveAsync(image, "project-covers");
        project.CoverObjectPosition = position;
        await _context.SaveChangesAsync();

        _images.Delete(previousUrl);
        return new CoverDto(project.CoverImageUrl, project.CoverObjectPosition);
    }

    public Task<bool> HasAccessAsync(int projectId, string userId)
        => AccessibleBy(userId).AnyAsync(p => p.Id == projectId);

    public async Task<List<ProjectMemberDetailDto>?> GetMembersAsync(int projectId, string userId)
    {
        if (!await HasAccessAsync(projectId, userId)) return null;

        return await _context.ProjectMembers
            .Where(m => m.ProjectId == projectId)
            .Select(m => new ProjectMemberDetailDto(
                m.UserId, m.User.UserName!, m.User.ProfilePictureUrl, m.Role.ToString(), m.JoinedAt))
            .ToListAsync();
    }

    public async Task<InviteResult> AddMemberAsync(int projectId, string email, string userId)
    {
        if (await FindOwnedAsync(projectId, userId) == null) return InviteResult.NotFound;

        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return InviteResult.UserNotFound;
        if (user.Id == userId) return InviteResult.SelfInvite;
        if (await _context.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == user.Id))
            return InviteResult.AlreadyMember;

        _context.ProjectMembers.Add(new ProjectMember { ProjectId = projectId, UserId = user.Id });
        await _context.SaveChangesAsync();
        return InviteResult.Invited;
    }

    public async Task<bool> RemoveMemberAsync(int projectId, string memberId, string userId)
    {
        if (await FindOwnedAsync(projectId, userId) == null) return false;

        var member = await _context.ProjectMembers
            .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == memberId);
        if (member == null) return false;

        _context.ProjectMembers.Remove(member);
        await _context.SaveChangesAsync();
        return true;
    }

    private IQueryable<Project> AccessibleBy(string userId)
        => _context.Projects.Where(p => p.OwnerId == userId || p.Members.Any(m => m.UserId == userId));

    private Task<Project?> FindOwnedAsync(int projectId, string userId)
        => _context.Projects.FirstOrDefaultAsync(p => p.Id == projectId && p.OwnerId == userId);
}
