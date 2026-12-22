using KanbanApp.Backend.Data;
using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Hubs;
using KanbanApp.Backend.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace KanbanApp.Backend.Services;

public class ColumnService : IColumnService
{
    private readonly ApplicationDbContext _context;
    private readonly IHubContext<KanbanHub> _hub;
    private readonly ImageStorage _images;

    public ColumnService(ApplicationDbContext context, IHubContext<KanbanHub> hub, ImageStorage images)
    {
        _context = context;
        _hub = hub;
        _images = images;
    }

    public async Task<ColumnSummaryDto> CreateAsync(int boardId, CreateColumnDto dto)
    {
        var column = new Column
        {
            Name = dto.Name,
            Position = dto.Position ?? await _context.Columns.CountAsync(c => c.BoardId == boardId),
            BoardId = boardId,
            Color = dto.Color ?? DefaultColors.Accent
        };
        _context.Columns.Add(column);
        await _context.SaveChangesAsync();

        var summary = ColumnSummaryDto.From(column);
        await _hub.Clients.Board(boardId).SendAsync("ColumnCreated", new { column = summary });
        return summary;
    }

    public async Task<ColumnSummaryDto?> UpdateAsync(int boardId, int columnId, UpdateColumnDto dto, string userId)
    {
        var column = await FindAsync(boardId, columnId);
        if (column == null) return null;

        column.Name = dto.Name;
        if (dto.Color != null) column.Color = dto.Color;
        if (dto.Position.HasValue) column.Position = dto.Position.Value;
        await _context.SaveChangesAsync();

        var summary = ColumnSummaryDto.From(column);
        await _hub.Clients.Board(boardId).SendAsync("ColumnUpdated", new { column = summary, movedByUserId = userId });
        return summary;
    }

    public async Task<ColumnDeleteResult> DeleteAsync(int boardId, int columnId)
    {
        var column = await FindAsync(boardId, columnId);
        if (column == null) return ColumnDeleteResult.NotFound;
        if (await _context.Cards.AnyAsync(c => c.ColumnId == columnId)) return ColumnDeleteResult.HasCards;

        _context.Columns.Remove(column);
        await _context.SaveChangesAsync();

        await _hub.Clients.Board(boardId).SendAsync("ColumnDeleted", new { columnId });
        return ColumnDeleteResult.Deleted;
    }

    public async Task<bool> ClearCardsAsync(int boardId, int columnId)
    {
        if (await FindAsync(boardId, columnId) == null) return false;

        var cards = await _context.Cards
            .Include(c => c.Images)
            .Where(c => c.ColumnId == columnId)
            .ToListAsync();

        _context.Cards.RemoveRange(cards);
        await _context.SaveChangesAsync();

        _images.Delete(cards.SelectMany(c => c.Images).Select(i => i.Url));
        return true;
    }

    private Task<Column?> FindAsync(int boardId, int columnId)
        => _context.Columns.FirstOrDefaultAsync(c => c.Id == columnId && c.BoardId == boardId);
}
