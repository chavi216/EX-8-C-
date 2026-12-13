namespace GemachApi.Dtos;

public record ItemDto(
    int ItemId,
    string Name,
    string Category,
    int TotalQuantity,
    int AvailableQuantity,
    decimal DepositPerUnit,
    bool IsOutOfStock);

public record ItemDetailsDto(
    int ItemId,
    string Name,
    string Category,
    int TotalQuantity,
    int AvailableQuantity,
    decimal DepositPerUnit,
    bool IsOutOfStock,
    string RowVersion); // Base64

public record UpdateItemDto(
    string Name,
    int TotalQuantity,
    decimal DepositPerUnit,
    string RowVersion); // הגרסה שהמנהל קיבל ב-GET
