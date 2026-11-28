# Setup guide

1. Install the .NET 8 SDK.
2. Install SQL Server LocalDB (included with Visual Studio, or SQL Server Express LocalDB).
3. Open a terminal in `MediCare.Web` and run `dotnet run` (first run needs internet for NuGet).
4. Open the URL from the terminal and log in with a demo account (see README).

Different SQL Server? Change `ConnectionStrings:DefaultConnection` in `MediCare.Web/appsettings.json`.

Optional settings in `appsettings.json`: Twilio, SendGrid and Azure:SignalR:ConnectionString.

Tests: `dotnet test` from the solution folder.
