using KanbanApp.Backend.DTOs;

namespace KanbanApp.Backend.Services;

public interface IColumnService
{
    Task<ColumnSummaryDto> CreateAsync(int boardId, CreateColumnDto dto);
    Task<ColumnSummaryDto?> UpdateAsync(int boardId, int columnId, UpdateColumnDto dto, string userId);
    Task<ColumnDeleteResult> DeleteAsync(int boardId, int columnId);
    Task<bool> ClearCardsAsync(int boardId, int columnId);
}

public enum ColumnDeleteResult
{
    Deleted,
    NotFound,
    HasCards
}
