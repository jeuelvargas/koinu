using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Koinu.Components;
using Koinu.Services;
using Koinu.Services.Contracts;
using Koinu.Services.Mongo;
using Koinu.Services.Repositories;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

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
builder.Services.AddScoped<IFavoriteService, MongoFavoriteService>();

// ------------------------------------------------------------------
// SIGN IN WITH GOOGLE
// The Google button only appears when Authentication:Google:ClientId and ClientSecret are set
// (in appsettings.Local.json or dotnet user-secrets).
// The cookie below only lives for the few seconds of a sign-in. KOINU's own login
// still uses UserSession + browser storage, so the rest of the app is unchanged.
// ------------------------------------------------------------------
const string ExternalScheme = "KoinuExternal";
var enabledProviders = new List<string>();

var authBuilder = builder.Services
    .AddAuthentication(ExternalScheme)
    .AddCookie(ExternalScheme, options =>
    {
        options.Cookie.Name = "koinu.external";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
    });

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authBuilder.AddGoogle(ExternalProviders.Google, options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.SignInScheme = ExternalScheme;
        options.CorrelationCookie.SameSite = SameSiteMode.Lax; // needed to sign in on http://localhost
    });
    enabledProviders.Add(ExternalProviders.Google);
}

builder.Services.AddSingleton(new ExternalProviders(enabledProviders));
builder.Services.AddSingleton<ExternalLoginService>();
builder.Services.AddScoped<IExternalAuthService, MongoExternalAuthService>();

// UI helpers (one per browser tab)
builder.Services.AddScoped<AppState>();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<ThemeService>();

var app = builder.Build();
app.Logger.LogInformation("Sign-in providers enabled: {Providers}", string.Join(", ", enabledProviders.DefaultIfEmpty("none")));

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/not-found", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found");
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAntiforgery();

app.MapStaticAssets();
// Sign-in step 1: a "Continue with ..." button sends the browser here,
// and we send it on to Google.
app.MapGet("/auth/external/{provider}", (string provider, ExternalProviders providers) =>
{
    var match = providers.Enabled.FirstOrDefault(p => string.Equals(p, provider, StringComparison.OrdinalIgnoreCase));
    if (match is null)
        return Results.Redirect($"/login?error={ExternalErrors.NotSetUp}");

    var properties = new AuthenticationProperties { RedirectUri = "/auth/external-callback" };
    properties.Items["koinu_provider"] = match;
    return Results.Challenge(properties, new[] { match });
});

// Sign-in step 2: Google send the person back here. We find or create their
// KOINU account, then pass on a one-time code to /auth/finish, which logs them in.
app.MapGet("/auth/external-callback", async (HttpContext http, ExternalLoginService logins) =>
{
    var result = await http.AuthenticateAsync(ExternalScheme);
    if (!result.Succeeded || result.Principal is null)
        return Results.Redirect($"/login?error={ExternalErrors.Cancelled}");

    string? provider = null;
    result.Properties?.Items.TryGetValue("koinu_provider", out provider);

    var principal = result.Principal;
    var subjectId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    var email = principal.FindFirst(ClaimTypes.Email)?.Value;
    var name = principal.FindFirst(ClaimTypes.Name)?.Value;

    // The temporary sign-in cookie has done its job.
    await http.SignOutAsync(ExternalScheme);

    var signIn = await logins.SignInAsync(provider ?? "", subjectId, email, name);
    if (!signIn.Success)
        return Results.Redirect($"/login?error={signIn.Error}");

    return Results.Redirect($"/auth/finish?code={signIn.Value}");
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
