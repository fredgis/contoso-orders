using System;
using System.Configuration;
using System.Data;
using Microsoft.Data.SqlClient;

namespace ContosoOrders
{
    // Plain ADO.NET data access. Connects to Azure SQL Managed Instance using the App
    // Service system-assigned managed identity (Microsoft Entra authentication); the
    // actual connection string is supplied by App Service at runtime.
    public static class OrdersRepository
    {
        private static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ContosoOrders"].ConnectionString; }
        }

        private static SqlConnection Open()
        {
            SqlConnection cn = new SqlConnection(ConnectionString);
            cn.Open();
            return cn;
        }

        public static DashboardModel GetDashboard()
        {
            DashboardModel model = new DashboardModel();
            using (SqlConnection cn = Open())
            {
                model.Server = GetServerInfo(cn);

                using (SqlCommand cmd = new SqlCommand(
                    "SELECT (SELECT COUNT(*) FROM dbo.Customers), (SELECT COUNT(*) FROM dbo.Orders), " +
                    "(SELECT COUNT(*) FROM ContosoArchive.dbo.ArchivedOrders), " +
                    "(SELECT ISNULL(SUM(Total), 0) FROM dbo.Orders WHERE OrderDate >= DATEADD(day, -30, SYSDATETIME()))", cn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    r.Read();
                    model.CustomerCount = r.GetInt32(0);
                    model.OrderCount = r.GetInt32(1);
                    model.ArchivedCount = r.GetInt32(2);
                    model.Revenue30Days = r.GetDecimal(3);
                }

                using (SqlCommand cmd = new SqlCommand(
                    "SELECT TOP (15) o.OrderId, c.Name, c.City, o.OrderDate, o.Status, o.Total " +
                    "FROM dbo.Orders AS o JOIN dbo.Customers AS c ON c.CustomerId = o.CustomerId " +
                    "ORDER BY o.OrderDate DESC, o.OrderId DESC", cn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        model.Orders.Add(new OrderRow
                        {
                            OrderId = r.GetInt32(0),
                            Customer = r.GetString(1),
                            City = r.GetString(2),
                            OrderDate = r.GetDateTime(3),
                            Status = r.GetString(4),
                            Total = r.GetDecimal(5)
                        });
                    }
                }

                using (SqlCommand cmd = new SqlCommand("SELECT TOP (50) CustomerId, Name FROM dbo.Customers ORDER BY CustomerId", cn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) { model.Customers.Add(new ListItem { Id = r.GetInt32(0), Label = r.GetString(1) }); }
                }

                using (SqlCommand cmd = new SqlCommand("SELECT ProductId, Name FROM dbo.Products ORDER BY ProductId", cn))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read()) { model.Products.Add(new ListItem { Id = r.GetInt32(0), Label = r.GetString(1) }); }
                }
            }
            return model;
        }

        // Full history of a customer, current orders and archived ones, through the cross-database view.
        public static HistoryModel GetHistory(int customerId)
        {
            HistoryModel model = new HistoryModel();
            model.CustomerId = customerId;
            using (SqlConnection cn = Open())
            {
                model.Server = GetServerInfo(cn);

                using (SqlCommand cmd = new SqlCommand("SELECT Name FROM dbo.Customers WHERE CustomerId = @id", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = customerId;
                    object name = cmd.ExecuteScalar();
                    model.CustomerName = name == null ? "Unknown customer" : (string)name;
                }

                using (SqlCommand cmd = new SqlCommand(
                    "SELECT OrderId, OrderDate, Status, Total, IsArchived FROM dbo.vCustomerHistory " +
                    "WHERE CustomerId = @id ORDER BY OrderDate DESC", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = customerId;
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            model.Orders.Add(new OrderRow
                            {
                                OrderId = r.GetInt32(0),
                                OrderDate = r.GetDateTime(1),
                                Status = r.GetString(2),
                                Total = r.GetDecimal(3),
                                IsArchived = r.GetBoolean(4)
                            });
                        }
                    }
                }
            }
            return model;
        }

        public static int CreateOrder(int customerId, int productId, int quantity)
        {
            using (SqlConnection cn = Open())
            using (SqlCommand cmd = new SqlCommand("dbo.usp_CreateOrder", cn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
                cmd.Parameters.Add("@ProductId", SqlDbType.Int).Value = productId;
                cmd.Parameters.Add("@Quantity", SqlDbType.Int).Value = quantity;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public static ServerInfo GetServerInfo()
        {
            using (SqlConnection cn = Open())
            {
                return GetServerInfo(cn);
            }
        }

        private static ServerInfo GetServerInfo(SqlConnection cn)
        {
            ServerInfo info = new ServerInfo();
            string site = Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME");
            info.WebHost = string.IsNullOrEmpty(site) ? "IIS on " + Environment.MachineName : "Azure App Service";

            using (SqlCommand cmd = new SqlCommand(
                "SELECT @@SERVERNAME, CAST(SERVERPROPERTY('EngineEdition') AS int), " +
                "CAST(SERVERPROPERTY('Edition') AS nvarchar(128)), CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(64))", cn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                r.Read();
                info.DbServer = r.IsDBNull(0) ? "(unknown)" : r.GetString(0);
                int engineEdition = r.GetInt32(1);
                string edition = r.GetString(2);
                info.DbVersion = r.GetString(3);
                if (engineEdition == 8)
                {
                    info.DbEngine = "Azure SQL Managed Instance";
                    info.IsAzure = true;
                }
                else
                {
                    string major = info.DbVersion.Split('.')[0];
                    string product = major == "12" ? "SQL Server 2014" : "SQL Server " + major;
                    info.DbEngine = product + " " + edition.Replace(" (64-bit)", string.Empty);
                }
            }
            return info;
        }
    }
}
