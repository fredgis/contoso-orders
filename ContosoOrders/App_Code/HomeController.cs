using System;
using System.Web.Mvc;

namespace ContosoOrders.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult Index(string msg)
        {
            DashboardModel model = OrdersRepository.GetDashboard();
            model.Message = msg;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(int customerId, int productId, int quantity)
        {
            int orderId = OrdersRepository.CreateOrder(customerId, productId, Math.Max(1, Math.Min(quantity, 20)));
            return RedirectToAction("Index", new { msg = "Order " + orderId + " created." });
        }

        public ActionResult History(int id)
        {
            return View(OrdersRepository.GetHistory(id));
        }

        // Machine-readable status used by the demo scripts and the cockpit.
        public ActionResult Health()
        {
            ServerInfo info = OrdersRepository.GetServerInfo();
            return Json(new
            {
                status = "ok",
                webHost = info.WebHost,
                dbServer = info.DbServer,
                dbEngine = info.DbEngine,
                dbVersion = info.DbVersion,
                isAzure = info.IsAzure
            }, JsonRequestBehavior.AllowGet);
        }
    }
}
