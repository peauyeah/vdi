using Microsoft.OpenApi.Models;
using StringAnagramDiscount.Api.Data;
using StringAnagramDiscount.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services (FR-01, FR-02 murni; FR-03 transaksional ke DB) ----------
builder.Services.AddSingleton<ISplitStringService, SplitStringService>();
builder.Services.AddSingleton<IAnagramService, AnagramService>();
builder.Services.AddSingleton<IDiscountService, DiscountService>();

// ---------- Repository FR-03 ----------
var provider = builder.Configuration["Database:Provider"] ?? "InMemory";
var connectionString = builder.Configuration.GetConnectionString("SqlServer");

if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
{
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException(
            "Database:Provider = SqlServer tetapi ConnectionStrings:SqlServer kosong. " +
            "Isi connection string SQL Server di appsettings.json / environment variable ConnectionStrings__SqlServer.");

    builder.Services.AddSingleton<IDiscountRepository>(
        new SqlServerDiscountRepository(connectionString));
}
else
{
    builder.Services.AddSingleton<IDiscountRepository, InMemoryDiscountRepository>();
    builder.Logging.AddFilter("StringAnagramDiscount.Api.Data.InMemoryDiscountRepository", LogLevel.Warning);
}

// ---------- Controllers + Swagger ----------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "String, Anagram & Discount API",
        Version = "v1",
        Description = "Backend .NET Core (5+) — FR-01 Split String, FR-02 Anagram, FR-03 Perhitungan Diskon (BRD v1.0)."
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.Logger.LogInformation(
    "Database provider aktif: {Provider}. " +
    (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase)
        ? "Transaksi diskon disimpan ke SQL Server."
        : "MODE DEMO InMemory: ubah Database:Provider menjadi SqlServer untuk menyimpan ke SQL Server."),
    provider);

app.Run();
