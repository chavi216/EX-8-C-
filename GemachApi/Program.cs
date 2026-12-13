using GemachApi.Data;
using GemachApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// DbContext - מחרוזת החיבור נקראת מ-appsettings.json (ConnectionStrings:Gemach). מחזור חיים: Scoped
builder.Services.AddDbContext<GemachContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Gemach")));

// שירותים שמשתמשים ב-GemachContext - Scoped, כמו ה-DbContext עצמו (מופע אחד לכל בקשה)
builder.Services.AddScoped<IItemService, ItemService>();
builder.Services.AddScoped<ILoanService, LoanService>();

// ניסוי ב2: רישום שגוי בכוונה - האפליקציה נכשלת בעלייה
// builder.Services.AddSingleton<ILoanService, LoanService>();

// המחשבון חסר מצב ותלוי רק ב-IConfiguration (שהוא Singleton) - לכן Singleton
builder.Services.AddSingleton<IDepositCalculator, DepositCalculator>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
