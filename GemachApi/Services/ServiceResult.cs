namespace GemachApi.Services;

public enum ServiceStatus
{
    Ok,
    NotFound,
    BadRequest,
    Conflict
}

// תוצאה של פעולת שירות: הצלחה עם נתונים, או כישלון עם סטטוס והודעה.
// כך השירותים לא מכירים HTTP, וה-Controller מתרגם את הסטטוס לקוד תשובה.
public class ServiceResult<T>
{
    public ServiceStatus Status { get; private init; }
    public T? Data { get; private init; }
    public string? Error { get; private init; }

    public bool IsSuccess => Status == ServiceStatus.Ok;

    public static ServiceResult<T> Ok(T data) => new() { Status = ServiceStatus.Ok, Data = data };
    public static ServiceResult<T> NotFound(string error) => new() { Status = ServiceStatus.NotFound, Error = error };
    public static ServiceResult<T> BadRequest(string error) => new() { Status = ServiceStatus.BadRequest, Error = error };

    // ב-Conflict אפשר לצרף את הערכים העדכניים מהמסד
    public static ServiceResult<T> Conflict(string error, T? current = default) =>
        new() { Status = ServiceStatus.Conflict, Error = error, Data = current };
}
