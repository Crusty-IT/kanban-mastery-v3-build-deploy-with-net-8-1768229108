namespace KanbanApp.Backend.Services;

using DTOs;

public interface ICardService
{
    Task<CardDto?> CreateAsync(int boardId, CreateCardDto dto, string userId);
    Task<CardDto?> UpdateAsync(int boardId, int cardId, UpdateCardDto dto, string userId);
    Task<bool> DeleteAsync(int boardId, int cardId, string userId);
    Task<CardDto?> AssignCardAsync(int boardId, int cardId, string userId, string assignedByUserId);
    Task<List<CardDto>> SearchAsync(int boardId, string query);
    Task<CardImageDto?> AddImageAsync(int boardId, int cardId, IFormFile image, string position, string userId);
    Task<bool> DeleteImageAsync(int boardId, int cardId, int imageId);
}
