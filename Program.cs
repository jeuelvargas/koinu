using Koinu.Components;
using Koinu.Services;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;
using Koinu.Services.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Blazor: pages are interactive (buttons and forms run C# on the server).
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
// ------------------------------------------------------------------    
//MONGODB & BACKGROUND JOBS
builder.Services.Configure<MongoSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.AddSingleton<MongoDbContext>();
builder.Services.AddHostedService<NightlyAutoSaveJob>(); // <-- Runs nightly at 9:00 PM PHT automatically
builder.Services.AddScoped<UserSession>();
// ------------------------------------------------------------------
// ------------------------------------------------------------------
// DATA SERVICES
// The UI only talks to the interfaces in Services/Contracts.
// Right now they are "mock" classes with sample data (Services/Mock).
// BACKEND TEAM: write real classes (MongoDB) that implement the same
// interfaces, then change ONLY these lines, e.g.
//   builder.Services.AddScoped<IGoalService, MongoGoalService>();
// ------------------------------------------------------------------
builder.Services.AddScoped<IAuthService, MongoAuthService>();
builder.Services.AddScoped<IUserService, MongoUserService>();
builder.Services.AddScoped<IBudgetService, MongoBudgetService>();
builder.Services.AddScoped<ITransactionService, MongoTransactionService>();
builder.Services.AddScoped<ICategoryService, MongoCategoryService>();
builder.Services.AddScoped<IGoalService, MongoGoalService>();
builder.Services.AddScoped<ISavingsTransferService, MongoSavingsTransferService>();
builder.Services.AddScoped<IHistoryService, MongoHistoryService>();
builder.Services.AddScoped<IProfileService, MongoProfileService>();

// UI helpers (one per browser tab)
builder.Services.AddScoped<UserSession>();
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
