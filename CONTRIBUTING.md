# Working on KOINU together

## 1. How the project is organized

```
koinu/
├── Program.cs                 Starts the app. Chooses which data services to use (mock or real).
├── Koinu.csproj               Project settings (.NET 10). Packages are added here.
├── appsettings.json           Settings (backend: connection strings go here or in appsettings.Local.json).
├── Components/
│   ├── App.razor              The HTML page shell: fonts, CSS, Blazor script.
│   ├── Routes.razor           Matches an address like /dashboard to a page.
│   ├── AppPage.cs             Base class for signed-in pages (loads the student, then the page data).
│   ├── _Imports.razor         "using" lines shared by every .razor file.
│   ├── Layout/
│   │   ├── MainLayout.razor   Sidebar, header (title, avatar), phone tab bar, logout.
│   │   └── PublicLayout.razor Layout without sidebar (Landing, Login, Register).
│   ├── Pages/
│   │   ├── Public/            Landing, Login, Register, NotFound
│   │   └── Main/              Dashboard, Expenses, Savings, GoalDetails (first half)
│   │                          Transfer, History, Settings (second half)
│   └── Shared/                Reusable UI: Modal, ConfirmDialog, ExpenseModal, GoalModal,
│                              CategoryModal, AddMoneyModal, TransactionDetailModal,
│                              CategoryPicker, TxItem, ProgressBar, Stamps, Icon, Logo, ...
├── Models/                    Plain C# classes the UI shows (Goal, Transaction, Category, ...).
├── Services/
│   ├── Contracts/             INTERFACES = the agreement between UI and backend.
│   ├── Mock/                  Fake data for the UI phase (delete when the backend is ready).
│   ├── AppState.cs            Signed-in student shared by layout and pages.
│   ├── ToastService.cs        "Expense saved" messages.
│   └── Fmt.cs                 Money format: ₱1,500.00
└── wwwroot/
    ├── css/                   tokens.css (colors), base, components, layout, pages/*.css
    └── img/                   Logo SVGs
```

## 2. Who owns what

| Area | Files | Owner |
|---|---|---|
| Landing, Login, Register | `Components/Pages/Public/*`, `wwwroot/css/pages/landing.css`, `auth.css` | First-half UI |
| Dashboard, Daily Expenses | `Pages/Main/Dashboard.razor`, `Expenses.razor`, `css/pages/dashboard.css`, `expenses.css` | First-half UI |
| My Savings, Goal Details | `Pages/Main/Savings.razor`, `GoalDetails.razor`, `css/pages/savings.css` | First-half UI |
| Transfer, History, Settings | `Pages/Main/Transfer.razor`, `History.razor`, `Settings.razor`, `css/pages/transfer.css`, `history.css`, `settings.css`, `Shared/Toggle.razor` | Second-half UI |
| Shared look | `Components/Shared/*`, `Components/Layout/*`, `css/tokens.css`, `base.css`, `components.css`, `layout.css` | Everyone: ask in the group chat before changing |
| Data | `Services/Contracts/*`, `Models/*` | UI + backend agree together |
| Backend + database | New folder `Services/Mongo/` (or similar), `Program.cs` service lines | Backend + database team |

## 3. Git rules

- Never work directly on `main`. Make a branch for each task:
  - `feature/<page>-<what>` e.g. `feature/history-filters`
  - `fix/<what>` e.g. `fix/dashboard-mobile-spacing`
- Commit small and often with clear messages: `Add category breakdown to Daily Expenses`.
- Push your branch and open a **Pull Request** on GitHub. Another member reviews, then merge.
- Before starting new work: switch to `main` and **Pull** to get everyone's changes.

## 4. How the backend plugs in (no page changes needed)

Every page talks to an **interface** in `Services/Contracts`, never to the database. Today those interfaces are filled by the **mock** classes in `Services/Mock`.

To connect MongoDB:

1. Add the driver: `dotnet add package MongoDB.Driver`
2. Create a folder such as `Services/Mongo/` with classes that implement the same interfaces, e.g. `public class MongoGoalService : IGoalService { ... }`.
3. In `Program.cs`, replace each mock line with the real one:
   ```csharp
   // before
   builder.Services.AddScoped<IGoalService, MockGoalService>();
   // after
   builder.Services.AddScoped<IGoalService, MongoGoalService>();
   ```
4. Run the app. Every page now uses real data.

**What each interface needs**

| Interface | Methods | Used by |
|---|---|---|
| `IAuthService` | `LoginAsync`, `RegisterAsync`, `LogoutAsync`, `SendPasswordResetAsync` | Login, Register, logout |
| `IUserService` | `GetCurrentUserAsync` | Sidebar, avatar, greeting |
| `IBudgetService` | `GetTodaySummaryAsync` (allowance − expenses − transfers) | Dashboard, Daily Expenses |
| `ITransactionService` | `GetTodayExpensesAsync`, `GetRecentAsync`, `AddExpenseAsync`, `UpdateExpenseAsync`, `DeleteAsync` | Dashboard, Daily Expenses, pop-ups |
| `ICategoryService` | `GetAllAsync`, `CreateAsync` | Category chips, New category pop-up |
| `IGoalService` | `GetAllAsync`, `GetAsync`, `CreateAsync`, `UpdateAsync`, `DeleteAsync`, `AddMoneyAsync`, `GetContributionsAsync` | My Savings, Goal Details, Dashboard |
| `ISavingsTransferService` | `TransferAsync` (from today's remaining allowance into a goal) | Savings Transfer |
| `IHistoryService` | `GetRangeAsync(from, to)` | Transaction History, Savings Transfer |
| `IProfileService` | `UpdateProfileAsync`, `SetAutoSaveAsync`, `ChangePasswordAsync` | Settings, Savings Transfer |

**Rules the backend should keep** (the UI already assumes them):

- Remaining today = daily allowance − today's expenses − today's transfers/Auto-Save. "Add Money" does **not** reduce it.
- When remaining is below ₱0 the student is **overspent**: transfers and Auto-Save are paused.
- Every ₱100 in total savings fills one stamp; 10 stamps = one completed card.
- Built-in categories: Fare (bus, lavender), Food / Snacks (utensils, butter), Printing (printer, pink), Supplies (pencil, mint).
- Deleting a savings deposit takes the money back out of its goal.

The second-half mock services are in `Services/Mock/MockSecondHalfServices.cs`. If you add a method to any interface, add it to the mock class too so the app keeps building.

- A transfer must fail when the student is overspent or the amount is more than what's left today.
- Auto-Save (nightly at 9:00 PM) is a backend job: move today's remaining allowance into `AutoSaveGoalId` with Source = AutoSave, skipped when overspent.

## 5. Design rules

- Use the colors in `wwwroot/css/tokens.css`, never new hex codes.
- Reuse classes: `card`, `btn btn-primary`, `btn btn-secondary`, `chip`, `badge`, `field` + `input`.
- Reuse components: `<Modal>`, `<ConfirmDialog>`, `<EmptyState>`, `<ProgressBar>`, `<Icon Name="...">`.
- Every page must work at phone width (390px). Test with Chrome DevTools → device toolbar.
- Money is always shown with `Fmt.Peso(amount)` → ₱1,500.00.
