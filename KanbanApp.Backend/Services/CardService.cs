namespace KanbanApp.Backend.Services;

using Data;
using DTOs;
using Models;
using Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

public class CardService : ICardService
{
    private readonly ApplicationDbContext _context;
    private readonly IHubContext<KanbanHub> _hub;
    private readonly CardChangeQueue _cardChanges;
    private readonly ImageStorage _images;

    public CardService(ApplicationDbContext context, IHubContext<KanbanHub> hub, CardChangeQueue cardChanges, ImageStorage images)
    {
        _context = context;
        _hub = hub;
        _cardChanges = cardChanges;
        _images = images;
    }

    public async Task<CardDto?> CreateAsync(int boardId, CreateCardDto dto, string userId)
    {
        if (!await ColumnExistsAsync(boardId, dto.ColumnId)) return null;

        var card = new Card
        {
            Title = dto.Title,
            Description = dto.Description,
            ColumnId = dto.ColumnId,
            Position = await GetNextPositionAsync(dto.ColumnId),
            DueDate = ToUtc(dto.DueDate),
            Priority = dto.Priority
        };
        _context.Cards.Add(card);
        await _context.SaveChangesAsync();

        var created = CardDto.From(card);
        await _hub.Clients.Board(boardId).SendAsync("CardCreated", new { card = created, columnId = card.ColumnId });

        _cardChanges.Enqueue(new CardChange(CardChangeType.Created, boardId, card.Title, userId));

        return created;
    }

    public async Task<CardDto?> UpdateAsync(int boardId, int cardId, UpdateCardDto dto, string userId)
    {
        var card = await FindCardAsync(boardId, cardId);
        if (card == null || !await ColumnExistsAsync(boardId, dto.ColumnId)) return null;

        var fromColumnId = card.ColumnId;
        var previousAssigneeId = card.AssignedToUserId;

        card.Title = dto.Title;
        card.Description = dto.Description;
        card.ColumnId = dto.ColumnId;
        card.AssignedToUserId = dto.AssignedToUserId;
        card.DueDate = ToUtc(dto.DueDate);
        card.Priority = dto.Priority;

        var hasChanges = _context.Entry(card).State == EntityState.Modified;
        var isMoved = fromColumnId != card.ColumnId;
        if (isMoved || dto.Position.HasValue) await PlaceAsync(card, dto.Position);

        var newAssigneeId = card.AssignedToUserId != previousAssigneeId ? card.AssignedToUserId : null;
        var notification = await AddAssignmentNotificationAsync(card, newAssigneeId, userId);
        await _context.SaveChangesAsync();

        var updated = CardDto.From(card);
        var board = _hub.Clients.Board(boardId);

        if (isMoved || dto.Position.HasValue)
        {
            await board.SendAsync("CardMoved", new
            {
                cardId,
                fromColumnId,
                toColumnId = card.ColumnId,
                newPosition = card.Position,
                movedByUserId = userId
            });
        }

        await board.SendAsync("CardUpdated", new { card = updated });
        await SendNotificationAsync(notification);

        if (hasChanges)
        {
            var changeType = isMoved ? CardChangeType.Moved : CardChangeType.Updated;
            _cardChanges.Enqueue(new CardChange(changeType, boardId, card.Title, userId, newAssigneeId));
        }

        return updated;
    }

    public async Task<bool> DeleteAsync(int boardId, int cardId, string userId)
    {
        var card = await FindCardAsync(boardId, cardId);
        if (card == null) return false;

        var imageUrls = card.Images.Select(i => i.Url).ToList();
        _context.Cards.Remove(card);
        await _context.SaveChangesAsync();

        await _hub.Clients.Board(boardId).SendAsync("CardDeleted", new { cardId, columnId = card.ColumnId });

        _cardChanges.Enqueue(new CardChange(CardChangeType.Deleted, boardId, card.Title, userId));
        _images.Delete(imageUrls);

        return true;
    }

    public async Task<CardDto?> AssignCardAsync(int boardId, int cardId, string userId, string assignedByUserId)
    {
        var card = await FindCardAsync(boardId, cardId);
        if (card == null) return null;

        var newAssigneeId = userId != card.AssignedToUserId ? userId : null;
        card.AssignedToUserId = userId;

        var notification = await AddAssignmentNotificationAsync(card, newAssigneeId, assignedByUserId);
        await _context.SaveChangesAsync();
        await SendNotificationAsync(notification);

        var assignedUser = await _context.Users.FindAsync(userId);
        await _hub.Clients.Board(boardId).SendAsync("CardAssigned", new
        {
            cardId,
            assignedToUserId = userId,
            assignedToUserName = assignedUser?.UserName
        });

        if (newAssigneeId != null)
            _cardChanges.Enqueue(new CardChange(CardChangeType.Updated, boardId, card.Title, assignedByUserId, newAssigneeId));

        return CardDto.From(card);
    }

    public async Task<List<CardDto>> SearchAsync(int boardId, string query)
    {
        var q = query.ToLower();
        var cards = await _context.Cards
            .Include(c => c.Images)
            .Where(c => c.Column.BoardId == boardId &&
                        (c.Title.ToLower().Contains(q) ||
                         (c.Description != null && c.Description.ToLower().Contains(q))))
            .Take(100)
            .ToListAsync();
        return cards.Select(CardDto.From).ToList();
    }

    public async Task<CardImageDto?> AddImageAsync(int boardId, int cardId, IFormFile image, string position, string userId)
    {
        var card = await FindCardAsync(boardId, cardId);
        if (card == null) return null;

        var previousImages = card.Images.ToList();
        var url = await _images.SaveAsync(image, "card-images");
        var cardImage = new CardImage
        {
            CardId = cardId,
            FileName = Path.GetFileName(url),
            Url = url,
            ContentType = image.ContentType,
            ObjectPosition = position,
            UploadedByUserId = userId
        };

        _context.CardImages.RemoveRange(previousImages);
        _context.CardImages.Add(cardImage);
        await _context.SaveChangesAsync();

        _images.Delete(previousImages.Select(i => i.Url));
        return CardImageDto.From(cardImage);
    }

    public async Task<bool> DeleteImageAsync(int boardId, int cardId, int imageId)
    {
        var image = await _context.CardImages
            .FirstOrDefaultAsync(i => i.Id == imageId && i.CardId == cardId && i.Card.Column.BoardId == boardId);
        if (image == null) return false;

        _context.CardImages.Remove(image);
        await _context.SaveChangesAsync();

        _images.Delete(image.Url);
        return true;
    }

    private Task<Card?> FindCardAsync(int boardId, int cardId)
        => _context.Cards
            .Include(c => c.Images)
            .FirstOrDefaultAsync(c => c.Id == cardId && c.Column.BoardId == boardId);

    private Task<bool> ColumnExistsAsync(int boardId, int columnId)
        => _context.Columns.AnyAsync(c => c.Id == columnId && c.BoardId == boardId);

    private async Task<int> GetNextPositionAsync(int columnId)
        => (await _context.Cards.Where(c => c.ColumnId == columnId).MaxAsync(c => (int?)c.Position) ?? -1) + 1;

    private async Task PlaceAsync(Card card, int? position)
    {
        var cards = await _context.Cards
            .Where(c => c.ColumnId == card.ColumnId && c.Id != card.Id)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync();

        cards.Insert(Math.Clamp(position ?? cards.Count, 0, cards.Count), card);
        for (var i = 0; i < cards.Count; i++) cards[i].Position = i;
    }

    private async Task<Notification?> AddAssignmentNotificationAsync(Card card, string? assigneeId, string assignedByUserId)
    {
        if (string.IsNullOrEmpty(assigneeId) || assigneeId == assignedByUserId) return null;

        var assignedByUser = await _context.Users.FindAsync(assignedByUserId);
        var notification = new Notification
        {
            UserId = assigneeId,
            CardId = card.Id,
            Message = $"You have been assigned to card \"{card.Title}\" by {assignedByUser?.UserName ?? "someone"}."
        };
        _context.Notifications.Add(notification);
        return notification;
    }

    private async Task SendNotificationAsync(Notification? notification)
    {
        if (notification == null) return;

        await _hub.Clients.User(notification.UserId).SendAsync("NotificationReceived", new
        {
            id = notification.Id,
            message = notification.Message,
            isRead = false,
            createdAt = notification.CreatedAt,
            cardId = notification.CardId
        });
    }

    private static DateTime? ToUtc(DateTime? value)
        => value.HasValue && value.Value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
            : value?.ToUniversalTime();
}
