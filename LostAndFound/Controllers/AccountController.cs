using System.Linq;
using System.Web.Mvc;
using LostAndFound.Infrastructure;
using LostAndFound.Models;

namespace LostAndFound.Controllers
{
    public class AccountController : Controller
    {
        private readonly LostAndFoundContext db = new LostAndFoundContext();

        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(User user)
        {
            if (!ModelState.IsValid)
                return View(user);

            if (db.Users.Any(u => u.StudentId == user.StudentId))
            {
                ViewBag.Message = "Student ID already registered.";
                return View(user);
            }

            if (db.Users.Any(u => u.Email == user.Email))
            {
                ViewBag.Message = "Email already registered.";
                return View(user);
            }

            user.Role         = "User";
            user.UserName     = user.StudentId;
            user.PasswordHash = PasswordHasher.Hash(user.Password);
            user.Password     = null;
            user.ConfirmPassword = null;
            db.Users.Add(user);
            db.SaveChanges();

            TempData["RegisterSuccess"] = "Account created successfully. Please log in.";
            return RedirectToAction("Login");
        }

        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string studentId, string password)
        {
            if (string.IsNullOrWhiteSpace(studentId) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Message = "Please enter your Student ID and password.";
                return View();
            }

            var id = studentId.Trim();

            if (LoginThrottle.IsLocked(id))
            {
                ViewBag.Message = "Too many failed attempts. Please try again in "
                                + LoginThrottle.LockoutMinutes + " minutes.";
                return View();
            }

            var user = db.Users.FirstOrDefault(u => u.StudentId == id);

            if (user == null || !PasswordHasher.Verify(password, user.PasswordHash))
            {
                LoginThrottle.RecordFailure(id);
                ViewBag.Message = "Invalid Student ID or password.";
                return View();
            }

            LoginThrottle.RecordSuccess(id);
            Session.Clear();
            Session["UserId"]   = user.UserId;
            Session["UserName"] = !string.IsNullOrWhiteSpace(user.FullName) ? user.FullName : user.StudentId;
            Session["Role"]     = user.Role;

            if (string.Equals(user.Role, "Admin", System.StringComparison.OrdinalIgnoreCase))
                return RedirectToAction("Index", "Admin");

            return RedirectToAction("Index", "Home");
        }

        // POST only, so another site can't log users out with a hidden link.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
