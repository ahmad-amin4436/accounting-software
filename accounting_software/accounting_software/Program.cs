using accounting_software.Data;
using accounting_software.Hubs;
using accounting_software.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC + Razor.
builder.Services.AddControllersWithViews();

// EF Core (SQL Server / LocalDB).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Domain services.
builder.Services.AddScoped<LedgerService>();
builder.Services.AddScoped<accounting_software.Services.Rules.AccountResolver>();
builder.Services.AddScoped<accounting_software.Services.Rules.AutoJournalService>();
builder.Services.AddScoped<accounting_software.Services.SalesInvoiceService>();

// Real-time.
builder.Services.AddSignalR();
builder.Services.AddHostedService<LiveMetricsBroadcaster>();

var app = builder.Build();

// Apply migrations and seed on startup.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbSeeder.SeedAsync(db);
}

// HTTP pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.MapHub<FinanceHub>("/hubs/finance");

app.Run();
