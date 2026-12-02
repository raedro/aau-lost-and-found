using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using LostAndFound.Infrastructure;
using LostAndFound.Models;

namespace LostAndFound.Controllers
{
    public class ItemsController : Controller
    {
        private static readonly string[] AllowedImageExtensions  = { ".jpg", ".jpeg", ".png" };
        private static readonly string[] AllowedStatuses         = { "Pending", "Claimed", "Resolved", "Closed" };
        private const            int      MaxImageBytes           = 5 * 1024 * 1024;

        private readonly LostAndFoundContext db = new LostAndFoundContext();

        private bool IsLoggedIn()   => Session["UserId"] != null;
        private bool IsAdmin()      => Session["Role"]?.ToString() == "Admin";
        private int  CurrentUserId() => Session["UserId"] == null ? -1 : (int)Session["UserId"];

        private bool CanManageItem(Item item) =>
            item != null && (IsAdmin() || (IsLoggedIn() && item.UserId == CurrentUserId()));

        private string GetLocationName(int? locationId)
        {
            if (!locationId.HasValue) return "Not specified";
            var loc = db.Locations.Find(locationId.Value);
            return loc?.LocationName ?? "Not specified";
        }

        private bool IsValidLocationId(int? id) => id.HasValue && db.Locations.Any(l => l.LocationId == id.Value);
        private bool IsValidCategoryId(int? id) => id.HasValue && db.Categories.Any(c => c.CategoryId == id.Value);
        private bool IsValidItemType(string t)   => t == "Lost" || t == "Found";

        // The date comes from <input type="date"> as yyyy-MM-dd. It must be a real date, not in the future.
        private bool IsValidItemDate(string d)
        {
            System.DateTime parsed;
            return System.DateTime.TryParseExact(d, "yyyy-MM-dd",
                       System.Globalization.CultureInfo.InvariantCulture,
                       System.Globalization.DateTimeStyles.None, out parsed)
                   && parsed.Year >= 2000
                   && parsed <= Clock.Today;
        }

        private void ValidateItem(Item item, HttpPostedFileBase image)
        {
            if (!IsValidItemType(item.ItemType))
                ModelState.AddModelError("ItemType", "Please choose Lost or Found.");
            if (!IsValidItemDate(item.Date))
                ModelState.AddModelError("Date", "Please enter a valid date that is not in the future.");
            if (!IsValidCategoryId(item.CategoryId))
                ModelState.AddModelError("CategoryId", "Please select a valid category.");
            if (!IsValidLocationId(item.LocationId))
                ModelState.AddModelError("LocationId", "Please select a valid location.");
            if (!IsAllowedImage(image))
                ModelState.AddModelError("ImagePath", "Only JPG, JPEG, and PNG images are allowed.");
            if (!IsWithinSizeLimit(image))
                ModelState.AddModelError("ImagePath", "Image must be 5 MB or smaller.");
        }

        private bool IsAllowedImage(HttpPostedFileBase f)
        {
            if (f == null || f.ContentLength == 0) return true;

            var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(ext)) return false;

            if (string.IsNullOrEmpty(f.ContentType) ||
                !f.ContentType.StartsWith("image/", System.StringComparison.OrdinalIgnoreCase))
                return false;

            try
            {
                using (System.Drawing.Image.FromStream(f.InputStream, false, false)) { }
            }
            catch
            {
                return false;
            }
            finally
            {
                f.InputStream.Position = 0;
            }

            return true;
        }

        private bool IsWithinSizeLimit(HttpPostedFileBase f)
        {
            if (f == null || f.ContentLength == 0) return true;
            return f.ContentLength <= MaxImageBytes;
        }

        private string SaveImage(HttpPostedFileBase f) => ImageStorage.Current.Save(f);

        private void LoadDropDowns(int? catId = null, int? locId = null)
        {
            ViewBag.Categories = db.Categories.OrderBy(c => c.CategoryName)
                .Select(c => new SelectListItem
                {
                    Value    = c.CategoryId.ToString(),
                    Text     = c.CategoryName,
                    Selected = catId.HasValue && c.CategoryId == catId.Value
                }).ToList();

            ViewBag.Locations = db.Locations.OrderBy(l => l.LocationName)
                .Select(l => new SelectListItem
                {
                    Value    = l.LocationId.ToString(),
                    Text     = l.LocationName,
                    Selected = locId.HasValue && l.LocationId == locId.Value
                }).ToList();
        }

        public ActionResult Index(int? categoryId, int? locationId, string itemType, string status)
        {
            var items = db.Items.AsQueryable();

            if (categoryId.HasValue)
                items = items.Where(x => x.CategoryId == categoryId.Value);

            if (locationId.HasValue)
                items = items.Where(x => x.LocationId == locationId.Value);

            if (!string.IsNullOrWhiteSpace(itemType) && IsValidItemType(itemType))
                items = items.Where(x => x.ItemType == itemType);

            if (!string.IsNullOrWhiteSpace(status) && AllowedStatuses.Contains(status))
                items = items.Where(x => x.Status == status);

            LoadDropDowns(categoryId, locationId);
            ViewBag.SelectedItemType = itemType;
            ViewBag.SelectedStatus   = status;
            return View(items.ToList());
        }

        public ActionResult MyItems()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            int uid = CurrentUserId();
            return View(db.Items.Where(x => x.UserId == uid).ToList());
        }

        public ActionResult Details(int? id)
        {
            if (id == null) return RedirectToAction("Index");
            var item = db.Items.Find(id);
            if (item == null) return RedirectToAction("Index");

            var cat = item.CategoryId.HasValue ? db.Categories.Find(item.CategoryId.Value) : null;
            ViewBag.CategoryName = cat?.CategoryName ?? "Not specified";
            ViewBag.LocationName = GetLocationName(item.LocationId);
            return View(item);
        }

        public ActionResult Create()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            LoadDropDowns();

            var model = new Item();
            var user  = db.Users.Find(CurrentUserId());
            if (user != null)
            {
                model.ReporterName  = user.FullName;
                model.ReporterEmail = user.Email;
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Item item, HttpPostedFileBase ImageFile)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            ValidateItem(item, ImageFile);

            if (ModelState.IsValid)
            {
                item.Status    = "Pending";
                item.UserId    = CurrentUserId();
                item.ImagePath = SaveImage(ImageFile);
                db.Items.Add(item);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            LoadDropDowns(item.CategoryId, item.LocationId);
            return View(item);
        }

        public ActionResult Edit(int? id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (id == null) return RedirectToAction("Index");
            var item = db.Items.Find(id);
            if (item == null || !CanManageItem(item)) return RedirectToAction("Index");
            LoadDropDowns(item.CategoryId, item.LocationId);
            return View(item);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Item item, HttpPostedFileBase ImageFile)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            var existing = db.Items.Find(item.ItemId);
            if (existing == null || !CanManageItem(existing)) return RedirectToAction("Index");

            ValidateItem(item, ImageFile);

            if (ModelState.IsValid)
            {
                existing.Title        = item.Title;
                existing.Description  = item.Description;
                existing.ItemType     = item.ItemType;
                existing.Date         = item.Date;
                existing.CategoryId   = item.CategoryId;
                existing.LocationId   = item.LocationId;
                existing.ReporterName = item.ReporterName;
                existing.ReporterEmail= item.ReporterEmail;

                var img = SaveImage(ImageFile);
                string replaced = null;
                if (!string.IsNullOrWhiteSpace(img))
                {
                    replaced = existing.ImagePath;
                    existing.ImagePath = img;
                }

                db.SaveChanges();
                ImageStorage.Current.Delete(replaced);
                return RedirectToAction("Index");
            }

            LoadDropDowns(item.CategoryId, item.LocationId);
            return View(item);
        }

        public ActionResult Delete(int? id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (id == null) return RedirectToAction("Index");
            var item = db.Items.Find(id);
            if (item == null || !CanManageItem(item)) return RedirectToAction("Index");

            var cat = item.CategoryId.HasValue ? db.Categories.Find(item.CategoryId.Value) : null;
            ViewBag.CategoryName = cat?.CategoryName ?? "Not specified";
            ViewBag.LocationName = GetLocationName(item.LocationId);
            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            var item = db.Items.Find(id);
            if (item != null && CanManageItem(item))
            {

                var msgs = db.Messages.Where(m => m.ItemId == id).ToList();
                db.Messages.RemoveRange(msgs);

                var claims = db.Claims.Where(c => c.ItemId == id).ToList();
                db.Claims.RemoveRange(claims);

                var image = item.ImagePath;
                db.Items.Remove(item);
                db.SaveChanges();
                ImageStorage.Current.Delete(image);
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Claim(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var item = db.Items.Find(id);
            if (item == null) return RedirectToAction("Index");

            if (item.UserId == CurrentUserId())
            {
                TempData["Error"] = "You cannot claim your own item.";
                return RedirectToAction("Details", new { id });
            }
            if (item.Status != "Pending")
            {
                TempData["Error"] = "This item is not available for claiming.";
                return RedirectToAction("Details", new { id });
            }

            int uid = CurrentUserId();
            bool alreadyRequested = db.Claims.Any(c => c.ItemId == id && c.UserId == uid && c.Status == "Pending");
            if (alreadyRequested)
            {
                TempData["Error"] = "You already have a pending claim request for this item.";
                return RedirectToAction("Details", new { id });
            }

            db.Claims.Add(new Claim
            {
                ItemId    = id,
                UserId    = uid,
                ClaimDate = Clock.Now,
                Status    = "Pending"
            });
            db.SaveChanges();

            TempData["Success"] = "Your claim request has been submitted and is awaiting admin review.";
            return RedirectToAction("Details", new { id });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
