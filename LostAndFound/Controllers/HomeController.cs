using System.Linq;
using System.Web.Mvc;
using LostAndFound.Models;

namespace LostAndFound.Controllers
{
    public class HomeController : Controller
    {
        private readonly LostAndFoundContext db = new LostAndFoundContext();

        public ActionResult Index()
        {
            ViewBag.TotalItems = db.Items.Count();
            ViewBag.LostItems  = db.Items.Count(x => x.ItemType == "Lost");
            ViewBag.FoundItems = db.Items.Count(x => x.ItemType == "Found");
            return View();
        }

        public ActionResult About()
        {
            ViewBag.Message = "AAU Lost & Found System – Al-Ahliyya Amman University.";
            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Contact the AAU Lost & Found support team.";
            return View();
        }

        public ActionResult NotFound()
        {
            Response.StatusCode = 404;
            Response.TrySkipIisCustomErrors = true;
            return View();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
