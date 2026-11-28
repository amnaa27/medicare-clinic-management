# Azure deployment

Not done automatically, you need your own Azure account.

## 1. Azure SQL Database
1. Create a SQL server and a database (for example MediCareDb) in the Azure portal.
2. Allow Azure services in the server firewall.
3. Copy the ADO.NET connection string.

## 2. App Service
1. Create a Web App: runtime .NET 8, Windows or Linux.
2. Application settings -> Connection strings: add `DefaultConnection` (type SQLAzure) with the Azure SQL string.
   The app creates the tables and demo data on first start.
3. Add Twilio and SendGrid settings if you want real SMS / email (`Twilio__AccountSid`, `Twilio__AuthToken`,
   `Twilio__FromNumber`, `SendGrid__ApiKey`, `SendGrid__FromEmail`).

## 3. Azure SignalR Service (optional)
Create an Azure SignalR Service, copy its connection string and add the app setting
`Azure__SignalR__ConnectionString`. The app switches to Azure SignalR when it is set.

## 4. CI/CD with GitHub Actions
1. Push the project to GitHub (branch `main`).
2. In the Web App press "Get publish profile" and save it as the GitHub secret `AZURE_WEBAPP_PUBLISH_PROFILE`.
3. Set `APP_NAME` in `.github/workflows/azure.yml` to your Web App name.
4. Every push to main builds, runs the tests and deploys.

## 5. Settings to add in the App Service (Configuration > Application settings)
| Name | Value | Why |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | the Azure SQL connection string | database |
| `WEBSITE_TIME_ZONE` | `Egypt Standard Time` | Azure runs on UTC. Without this, appointment slots and reminders are shifted by 2 to 3 hours (Windows App Service; on Linux use `TZ` = `Africa/Cairo`) |
| `Seed__DemoData` | `true` only for the final demo, then remove it | creates the demo accounts. Keep it off in real use |
| `Seed__AdminEmail` and `Seed__AdminPassword` | your admin account | creates the first admin when demo data is off |
| `Twilio__AccountSid`, `Twilio__AuthToken`, `Twilio__FromNumber` | your Twilio keys | SMS |
| `SendGrid__ApiKey`, `SendGrid__FromEmail` | your SendGrid keys | email |
| `Azure__SignalR__ConnectionString` | from Azure SignalR Service | real-time notifications |

Uploaded medical files are saved in `App_Data/uploads` on the server disk. This is fine for one instance; if you scale out to several instances, move them to Azure Blob Storage.
