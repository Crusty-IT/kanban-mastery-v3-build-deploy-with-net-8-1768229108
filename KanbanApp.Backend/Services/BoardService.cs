namespace KanbanApp.Backend.Services;

using Data;
using DTOs;
using Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public class BoardService : IBoardService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ImageStorage _images;

    public BoardService(ApplicationDbContext context, UserManager<ApplicationUser> userManager, ImageStorage images)
    {
        _context = context;
        _userManager = userManager;
        _images = images;
    }

    public async Task<List<BoardSummaryDto>> GetAllByUserAsync(string userId)
    {
        var boards = await _context.Boards
            .Where(b => b.BoardMembers.Any(bm => bm.UserId == userId))
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
        return boards.Select(BoardSummaryDto.From).ToList();
    }

    public async Task<BoardDetailDto?> GetByIdAsync(int boardId, string userId)
    {
        var board = await _context.Boards
            .Include(b => b.Columns.OrderBy(c => c.Position).ThenBy(c => c.Id))
            .ThenInclude(c => c.Cards.OrderBy(card => card.Position).ThenBy(card => card.Id))
            .ThenInclude(c => c.Images)
            .FirstOrDefaultAsync(b => b.Id == boardId);
        if (board == null) return null;

        return BoardDetailDto.From(board, await HasAccessAsync(boardId, userId, ownerOnly: true));
    }

    public async Task<BoardSummaryDto> CreateAsync(CreateBoardDto dto, string ownerUserId)
    {
        var board = new Board
        {
            Name = dto.BoardName,
            ProjectId = dto.ProjectId,
            Color = dto.Color ?? DefaultColors.Accent,
            BoardMembers = [new BoardMember { UserId = ownerUserId, Role = BoardRole.Owner }]
        };

        _context.Boards.Add(board);
        await _context.SaveChangesAsync();
        return BoardSummaryDto.From(board);
    }

    public async Task<BoardSummaryDto?> UpdateAsync(int boardId, UpdateBoardDto dto)
    {
        var board = await _context.Boards.FindAsync(boardId);
        if (board == null) return null;

        board.Name = dto.Name;
        board.Description = dto.Description;
        if (dto.Color != null) board.Color = dto.Color;

        await _context.SaveChangesAsync();
        return BoardSummaryDto.From(board);
    }

    public async Task<bool> DeleteAsync(int boardId)
    {
        var board = await _context.Boards.FindAsync(boardId);
        if (board == null) return false;

        var cardImageUrls = await _context.CardImages
            .Where(i => i.Card.Column.BoardId == boardId)
            .Select(i => i.Url)
            .ToListAsync();

        _context.Boards.Remove(board);
        await _context.SaveChangesAsync();

        _images.Delete([board.CoverImageUrl, .. cardImageUrls]);
        return true;
    }

    public async Task<CoverDto?> UpdateCoverAsync(int boardId, IFormFile? image, string? position)
    {
        var board = await _context.Boards.FindAsync(boardId);
        if (board == null) return null;

        var previousUrl = board.CoverImageUrl;
        board.CoverImageUrl = image == null ? null : await _images.SaveAsync(image, "board-covers");
        board.CoverObjectPosition = position;
        await _context.SaveChangesAsync();

        _images.Delete(previousUrl);
        return new CoverDto(board.CoverImageUrl, board.CoverObjectPosition);
    }

    public async Task<bool> IsMemberAsync(int boardId, string userId)
    {
        return await _context.BoardMembers
            .AnyAsync(m => m.BoardId == boardId && m.UserId == userId);
    }

    public Task<bool> HasAccessAsync(int boardId, string userId, bool ownerOnly = false)
        => _context.Boards.AnyAsync(b => b.Id == boardId &&
            (b.BoardMembers.Any(m => m.UserId == userId && (!ownerOnly || m.Role == BoardRole.Owner)) ||
             (b.Project != null && b.Project.OwnerId == userId)));

    public async Task<List<BoardMemberDto>> GetMembersAsync(int boardId)
    {
        return await _context.BoardMembers
            .Where(m => m.BoardId == boardId)
            .Select(m => new BoardMemberDto(
                m.UserId, m.User.Email, m.User.UserName, m.User.ProfilePictureUrl, m.Role.ToString()))
            .ToListAsync();
    }

    public async Task<InviteResult> AddMemberAsync(int boardId, string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null) return InviteResult.UserNotFound;
        if (await IsMemberAsync(boardId, user.Id)) return InviteResult.AlreadyMember;

        _context.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id });
        await _context.SaveChangesAsync();
        return InviteResult.Invited;
    }
}
