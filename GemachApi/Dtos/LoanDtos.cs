namespace GemachApi.Dtos;

public record LoanItemRequest(int ItemId, int Quantity);

public record CreateLoanRequest(int MemberId, DateOnly DueDate, List<LoanItemRequest> Items);

public record LoanItemDto(int ItemId, string ItemName, int Quantity);

public record LoanDto(
    int LoanId,
    int MemberId,
    string MemberName,
    DateTime LoanDate,
    DateOnly DueDate,
    DateTime? ReturnedAt,
    decimal DepositPaid,
    string Status,
    bool IsLate,
    List<LoanItemDto> Items);
