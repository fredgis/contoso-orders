# Contoso Orders

The order management website of Contoso.

- **Stack**: ASP.NET MVC 5, .NET Framework 4.7.2, ADO.NET.
- **Databases**: SQL Server 2014, `ContosoOrders` (customers, products, orders) and `ContosoArchive` (archived orders). The customer history page reads both through the `dbo.vCustomerHistory` view.
- **Hosting**: IIS on the `CONTOSO-SQL14` server, which also hosts SQL Server.
- **Configuration**: the connection string, with a SQL login, is in `Web.config`. The deployment sets the password on the server.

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
