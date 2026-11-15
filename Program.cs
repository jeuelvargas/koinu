using Koinu.Components;
using Koinu.Services;
using Koinu.Services.Contracts;
using Koinu.Services.Mock;

var builder = WebApplication.CreateBuilder(args);

// Blazor: pages are interactive (buttons and forms run C# on the server).
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ------------------------------------------------------------------
// DATA SERVICES
// The UI only talks to the interfaces in Services/Contracts.
// Right now they are "mock" classes with sample data (Services/Mock).
// BACKEND TEAM: write real classes (MongoDB) that implement the same
// interfaces, then change ONLY these lines, e.g.
//   builder.Services.AddScoped<IGoalService, MongoGoalService>();
// ------------------------------------------------------------------
builder.Services.AddSingleton<MockDataStore>();
builder.Services.AddScoped<IAuthService, MockAuthService>();
builder.Services.AddScoped<IUserService, MockUserService>();
builder.Services.AddScoped<IBudgetService, MockBudgetService>();
builder.Services.AddScoped<ITransactionService, MockTransactionService>();
builder.Services.AddScoped<ICategoryService, MockCategoryService>();
builder.Services.AddScoped<IGoalService, MockGoalService>();
builder.Services.AddScoped<ISavingsTransferService, MockSavingsTransferService>();
builder.Services.AddScoped<IHistoryService, MockHistoryService>();
builder.Services.AddScoped<IProfileService, MockProfileService>();

// UI helpers (one per browser tab)
builder.Services.AddScoped<AppState>();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<ThemeService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/not-found", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found");
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
