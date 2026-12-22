using KanbanApp.Backend.Models;

namespace KanbanApp.Backend.DTOs;

public record ColumnSummaryDto(int Id, string Name, int Position, string Color)
{
    public static ColumnSummaryDto From(Column column) => new(column.Id, column.Name, column.Position, column.Color);
}
