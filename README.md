# KOINU

A web app that helps students track their daily allowance (baon), log expenses and grow savings goals.

**Tech:** Blazor Web App (.NET 10, C#) · HTML5 + CSS3 · ASP.NET Core · MongoDB (backend phase)

## Run it

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) and the VS Code extension **C# Dev Kit**.
2. Open this folder in VS Code.
3. Open the terminal (**Terminal → New Terminal**) and run:

```bash
dotnet watch
```

4. The browser opens at http://localhost:5080. Save any file and the page reloads.

Demo login: any email + a password of 8 or more characters.

## Project status

| Part | Pages | Owner | Status |
|---|---|---|---|
| First-half UI | Landing, Login, Register, Dashboard, Daily Expenses, My Savings, Goal Details (+ pop-ups, app shell) | First-half UI developer | Done with sample data |
| Second-half UI | Savings Transfer, Transaction History, Settings / Profile | Second-half UI developer | Placeholder pages ready |
| Backend | Real services for the interfaces in `Services/Contracts` | Backend developers | Not started |
| Database | MongoDB collections + connection | Database developer | Not started |

Read **CONTRIBUTING.md** before you change anything. It explains the folders, who owns which file, and how the backend plugs in.
