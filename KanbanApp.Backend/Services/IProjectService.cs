using KanbanApp.Backend.DTOs;

namespace KanbanApp.Backend.Services;

public interface IProjectService
{
    Task<List<ProjectDto>> GetAllByUserAsync(string userId);
    Task<ProjectDetailDto?> GetByIdAsync(int projectId, string userId);
    Task<ProjectDto> CreateAsync(CreateProjectDto dto, string userId);
    Task<ProjectDto?> UpdateAsync(int projectId, UpdateProjectDto dto, string userId);
    Task<bool> DeleteAsync(int projectId, string userId);
    Task<CoverDto?> UpdateCoverAsync(int projectId, string userId, IFormFile? image, string? position);
    Task<bool> HasAccessAsync(int projectId, string userId);
    Task<List<ProjectMemberDetailDto>?> GetMembersAsync(int projectId, string userId);
    Task<InviteResult> AddMemberAsync(int projectId, string email, string userId);
    Task<bool> RemoveMemberAsync(int projectId, string memberId, string userId);
}
