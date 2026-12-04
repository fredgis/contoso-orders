using System;
using System.Collections.Generic;

namespace ContosoOrders
{
    public class OrderRow
    {
        public int OrderId { get; set; }
        public string Customer { get; set; }
        public string City { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
        public decimal Total { get; set; }
        public bool IsArchived { get; set; }
    }

    public class ListItem
    {
        public int Id { get; set; }
        public string Label { get; set; }
    }

    public class ServerInfo
    {
        public string WebHost { get; set; }
        public string DbServer { get; set; }
        public string DbEngine { get; set; }
        public string DbVersion { get; set; }
        public bool IsAzure { get; set; }
    }

    public class DashboardModel
    {
        public DashboardModel()
        {
            Orders = new List<OrderRow>();
            Customers = new List<ListItem>();
            Products = new List<ListItem>();
        }

        public List<OrderRow> Orders { get; set; }
        public List<ListItem> Customers { get; set; }
        public List<ListItem> Products { get; set; }
        public int CustomerCount { get; set; }
        public int OrderCount { get; set; }
        public int ArchivedCount { get; set; }
        public decimal Revenue30Days { get; set; }
        public ServerInfo Server { get; set; }
        public string Message { get; set; }
    }

    public class HistoryModel
    {
        public HistoryModel()
        {
            Orders = new List<OrderRow>();
        }

        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public List<OrderRow> Orders { get; set; }
        public ServerInfo Server { get; set; }
    }
}
