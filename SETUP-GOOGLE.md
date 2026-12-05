# KOINU: Google sign-in (Forgot password removed)

Google sign-in stays. Forgot password and the email sending are removed, so no Gmail App Password is needed any more.

## 1. Copy and delete
Copy ALL the files in this zip into the project folder, keeping the folders, and replace when asked. This zip is complete: it has every Google file, the Register and Login pages, and `Koinu.csproj` with the Google package already added.

Then **delete these 6 files** from the project, because nothing uses them now:
- `Services/Contracts/IEmailSender.cs`
- `Services/Contracts/IPasswordResetService.cs`
- `Services/SmtpEmailSender.cs`
- `Services/Mongo/MongoPasswordResetService.cs`
- `Components/Pages/Public/ResetPassword.razor`
- `SETUP-GOOGLE-AND-EMAIL.md` (replaced by this file)

Changed files: `Program.cs`, `Models/UserProfile.cs`, `Services/Mongo/MongoAuthService.cs`, `Services/Mongo/MongoProfileService.cs`, `Services/ExternalProviders.cs`, `Components/Pages/Public/Login.razor`, `appsettings.json`, `appsettings.Local.example.json`.

## 2. Settings
`appsettings.Local.json` (next to `Koinu.csproj`, never pushed to GitHub) only needs Google now. An `Email` section there does no harm, but nothing reads it:
```json
{
  "Authentication": { "Google": { "ClientId": "xxx.apps.googleusercontent.com", "ClientSecret": "xxx" } }
}
```

## 3. Test
Restart `dotnet watch`. The terminal should say `Sign-in providers enabled: Google`. The login page now has Remember me and the Google button, with no Forgot password link.

## 4. Things to know
- Accounts made with Google have no password and always sign in with Continue with Google.
- Someone who registered with an email and password who then uses Google with the same email lands in the same account.
- A password account whose person forgets the password has no way to reset it now. For the demo, make a new account, or edit the user in MongoDB.
