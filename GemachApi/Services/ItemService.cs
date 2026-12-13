using GemachApi.Data;
using GemachApi.Dtos;
using GemachApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace GemachApi.Services;

public interface IItemService
{
    List<ItemDto> GetAll();
    ItemDetailsDto? GetById(int id);
    ServiceResult<ItemDetailsDto> Update(int id, UpdateItemDto dto);
}

public class ItemService : IItemService
{
    private readonly GemachContext _db;

    public ItemService(GemachContext db)
    {
        _db = db;
    }

    public List<ItemDto> GetAll()
    {
        // IsOutOfStock לא קיים במסד, לכן קודם ToList ורק אז ממפים בזיכרון
        return _db.Items
            .AsNoTracking()
            .OrderBy(i => i.ItemId)
            .ToList()
            .Select(i => new ItemDto(i.ItemId, i.Name, i.Category, i.TotalQuantity,
                                     i.AvailableQuantity, i.DepositPerUnit, i.IsOutOfStock))
            .ToList();
    }

    public ItemDetailsDto? GetById(int id)
    {
        var item = _db.Items.AsNoTracking().FirstOrDefault(i => i.ItemId == id);
        return item == null ? null : ToDetails(item);
    }

    public ServiceResult<ItemDetailsDto> Update(int id, UpdateItemDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return ServiceResult<ItemDetailsDto>.BadRequest("שם הפריט חובה.");
        if (dto.TotalQuantity < 0)
            return ServiceResult<ItemDetailsDto>.BadRequest("הכמות הכוללת לא יכולה להיות שלילית.");
        if (dto.DepositPerUnit < 0)
            return ServiceResult<ItemDetailsDto>.BadRequest("הפיקדון ליחידה לא יכול להיות שלילי.");

        byte[] clientVersion;
        try
        {
            clientVersion = Convert.FromBase64String(dto.RowVersion ?? "");
        }
        catch (FormatException)
        {
            return ServiceResult<ItemDetailsDto>.BadRequest("rowVersion אינו מחרוזת Base64 תקינה.");
        }

        var item = _db.Items.Find(id);
        if (item == null)
            return ServiceResult<ItemDetailsDto>.NotFound($"פריט {id} לא נמצא.");

        // אם הגרסה שהלקוח שלח כבר לא עדכנית - אין טעם להמשיך
        if (!item.RowVersion.SequenceEqual(clientVersion))
            return ServiceResult<ItemDetailsDto>.Conflict(
                "הפריט שונה על ידי מישהו אחר מאז שנטען. אלה הערכים העדכניים.", ToDetails(item));

        // EF ישווה את RowVersion ב-WHERE של ה-UPDATE לגרסה שהלקוח שלח
        _db.Entry(item).Property(i => i.RowVersion).OriginalValue = clientVersion;

        int onLoan = item.TotalQuantity - item.AvailableQuantity;
        if (dto.TotalQuantity < onLoan)
            return ServiceResult<ItemDetailsDto>.BadRequest(
                $"אי אפשר להוריד את הכמות הכוללת ל-{dto.TotalQuantity}: כרגע מושאלות {onLoan} יחידות.");

        int diff = dto.TotalQuantity - item.TotalQuantity;
        item.Name = dto.Name.Trim();
        item.DepositPerUnit = dto.DepositPerUnit;
        item.TotalQuantity = dto.TotalQuantity;
        item.AvailableQuantity += diff; // הכמות הזמינה משתנה באותו הפרש

        try
        {
            _db.SaveChanges();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // מישהו שינה את הפריט בין הקריאה לשמירה
            var entry = ex.Entries.Single();
            var dbValues = entry.GetDatabaseValues();
            if (dbValues == null)
                return ServiceResult<ItemDetailsDto>.NotFound($"פריט {id} נמחק בינתיים.");

            var current = (Item)dbValues.ToObject();
            return ServiceResult<ItemDetailsDto>.Conflict(
                "הפריט שונה על ידי מישהו אחר מאז שנטען. אלה הערכים העדכניים.", ToDetails(current));
        }

        return ServiceResult<ItemDetailsDto>.Ok(ToDetails(item));
    }

    private static ItemDetailsDto ToDetails(Item i) =>
        new(i.ItemId, i.Name, i.Category, i.TotalQuantity, i.AvailableQuantity,
            i.DepositPerUnit, i.IsOutOfStock, Convert.ToBase64String(i.RowVersion));
}
