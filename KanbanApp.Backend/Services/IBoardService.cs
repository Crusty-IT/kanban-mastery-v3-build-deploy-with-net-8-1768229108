namespace KanbanApp.Backend.Services;

using DTOs;

public interface IBoardService
{
    Task<List<BoardSummaryDto>> GetAllByUserAsync(string userId);
    Task<BoardDetailDto?> GetByIdAsync(int boardId, string userId);
    Task<BoardSummaryDto> CreateAsync(CreateBoardDto dto, string ownerUserId);
    Task<BoardSummaryDto?> UpdateAsync(int boardId, UpdateBoardDto dto);
    Task<bool> DeleteAsync(int boardId);
    Task<CoverDto?> UpdateCoverAsync(int boardId, IFormFile? image, string? position);
    Task<bool> IsMemberAsync(int boardId, string userId);
    Task<bool> HasAccessAsync(int boardId, string userId, bool ownerOnly = false);
    Task<List<BoardMemberDto>> GetMembersAsync(int boardId);
    Task<InviteResult> AddMemberAsync(int boardId, string email);
}
