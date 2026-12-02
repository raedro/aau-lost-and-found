using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Web.Routing;
using LostAndFound.Models;

namespace LostAndFound.Controllers
{
    public class AdminController : Controller
    {
        private static readonly string[] AllowedStatuses = { "Pending", "Claimed", "Resolved", "Closed" };

        private readonly LostAndFoundContext db = new LostAndFoundContext();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (Session["UserId"] == null)
            {
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary(new { controller = "Account", action = "Login" }));
                return;
            }

            if (Session["Role"] == null || Session["Role"].ToString() != "Admin")
            {
                filterContext.Result = new RedirectToRouteResult(
                    new RouteValueDictionary(new { controller = "Home", action = "Index" }));
                return;
            }

            base.OnActionExecuting(filterContext);
        }

        public ActionResult Index()
        {
            return View(db.Items.ToList());
        }

        public ActionResult ChangeStatus(int? id)
        {
            if (id == null) return RedirectToAction("Index");

            var item = db.Items.Find(id);
            if (item == null) return RedirectToAction("Index");

            ViewBag.StatusOptions = BuildStatusList(item.Status);
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangeStatus(Item item)
        {
            if (item == null) return RedirectToAction("Index");

            var existing = db.Items.Find(item.ItemId);
            if (existing == null) return RedirectToAction("Index");

            if (!AllowedStatuses.Contains(item.Status))
            {
                ModelState.AddModelError("Status", "Invalid status value.");
                ViewBag.StatusOptions = BuildStatusList(existing.Status);
                return View(existing);
            }

            existing.Status = item.Status;
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteItem(int id)
        {
            var item = db.Items.Find(id);
            if (item != null)
            {

                var msgs = db.Messages.Where(m => m.ItemId == id).ToList();
                db.Messages.RemoveRange(msgs);

                var claims = db.Claims.Where(c => c.ItemId == id).ToList();
                db.Claims.RemoveRange(claims);

                var image = item.ImagePath;
                db.Items.Remove(item);
                db.SaveChanges();
                LostAndFound.Infrastructure.ImageStorage.Current.Delete(image);
            }
            return RedirectToAction("Index");
        }

        public ActionResult Claims()
        {
            var claims = db.Claims.OrderByDescending(c => c.ClaimDate).ToList();
            foreach (var c in claims)
            {
                var item = db.Items.Find(c.ItemId);
                c.ItemTitle = item != null ? item.Title : "Deleted item";

                var user = db.Users.Find(c.UserId);
                c.ClaimantName = user != null ? user.FullName : "Unknown";
            }
            return View(claims);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApproveClaim(int id)
        {
            var claim = db.Claims.Find(id);
            if (claim == null) return RedirectToAction("Claims");

            if (claim.Status != "Pending")
            {
                TempData["Error"] = "This claim request has already been processed.";
                return RedirectToAction("Claims");
            }

            var item = db.Items.Find(claim.ItemId);
            if (item == null)
            {
                TempData["Error"] = "The related item no longer exists.";
                return RedirectToAction("Claims");
            }
            if (item.Status != "Pending")
            {
                TempData["Error"] = "This item is no longer available for claiming.";
                return RedirectToAction("Claims");
            }

            claim.Status = "Approved";
            item.Status  = "Claimed";

            var others = db.Claims
                .Where(c => c.ItemId == claim.ItemId && c.ClaimId != claim.ClaimId && c.Status == "Pending")
                .ToList();
            foreach (var o in others) o.Status = "Rejected";

            db.SaveChanges();
            TempData["Success"] = "Claim approved. The item is now marked as Claimed.";
            return RedirectToAction("Claims");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RejectClaim(int id)
        {
            var claim = db.Claims.Find(id);
            if (claim == null) return RedirectToAction("Claims");

            if (claim.Status != "Pending")
            {
                TempData["Error"] = "This claim request has already been processed.";
                return RedirectToAction("Claims");
            }

            claim.Status = "Rejected";
            db.SaveChanges();
            TempData["Success"] = "Claim request rejected.";
            return RedirectToAction("Claims");
        }

        private List<SelectListItem> BuildStatusList(string selected = null)
        {
            return AllowedStatuses.Select(s => new SelectListItem
            {
                Text     = s,
                Value    = s,
                Selected = string.Equals(s, selected, StringComparison.OrdinalIgnoreCase)
            }).ToList();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
