# Contoso Orders

The order management website of Contoso.

- **Stack**: ASP.NET MVC 5, .NET Framework 4.7.2, ADO.NET (`Microsoft.Data.SqlClient`).
- **Databases**: Azure SQL Managed Instance, `ContosoOrders` (customers, products, orders) and `ContosoArchive` (archived orders). The customer history page reads both through the `dbo.vCustomerHistory` view.
- **Hosting**: Azure App Service (Windows), authenticating to SQL Managed Instance with its system-assigned managed identity.
- **Configuration**: the `ContosoOrders` connection string is supplied by App Service at runtime (App Service connection string/app setting). No SQL login or password is stored in `Web.config`; authentication uses `Authentication=Active Directory Managed Identity`.

## Build

```powershell
msbuild ContosoOrders.sln /restore /p:Configuration=Release
```

## Pages

| URL | Content |
|---|---|
| `/` | Key figures, latest orders, new order form |
| `/Home/History/{id}` | Full history of a customer, current and archived orders |
| `/Home/Health` | JSON status: web host and database engine |
