using MudBlazor.Services;
using MyApplication.Components;
using MUDBLAZORSPRINT2.Assignment;
using QuestPDF.Infrastructure;

// Add this before builder.Build();
QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// --- ALL SERVICE REGISTRATIONS GO HERE (Before builder.Build) ---

// 1. Register the HttpClient with a BaseAddress
builder.Services.AddScoped(sp => new HttpClient
{
    // MAKE SURE THIS PORT MATCHES YOUR BROWSER URL
    BaseAddress = new Uri("http://localhost:5039")
});

builder.Services.AddServerSideBlazor()
    .AddCircuitOptions(options => { options.DetailedErrors = true; });
// 2. Register MudBlazor
builder.Services.AddMudServices();

// 3. Register DataMgr for CSV file access
builder.Services.AddScoped<DataMgr>();
builder.Services.AddScoped<ExportService>();
builder.Services.AddScoped<AppState>();

// 4. Register Razor Components
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<DataMgr>();

// Remove the AddProtectedBrowserStorage() line entirely

// --- THE BUILDING LINE (The point of no return) ---
var app = builder.Build();

// --- CONFIGURATION GOES HERE (After builder.Build) ---

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();