using System;
using System.Linq;
using System.Web.Mvc;
using System.Web.Routing;
using LostAndFound.Infrastructure;
using LostAndFound.Models;

namespace LostAndFound.Controllers
{
    public class MessagesController : Controller
    {
        private readonly LostAndFoundContext db = new LostAndFoundContext();

        private bool IsLoggedIn()    => Session["UserId"] != null;
        private int  CurrentUserId() => Session["UserId"] == null ? -1 : (int)Session["UserId"];

        protected override void OnActionExecuting(ActionExecutingContext ctx)
        {
            if (!IsLoggedIn())
            {
                ctx.Result = new RedirectToRouteResult(
                    new RouteValueDictionary(new { controller = "Account", action = "Login" }));
                return;
            }
            base.OnActionExecuting(ctx);
        }

        public ActionResult Inbox()
        {
            int uid = CurrentUserId();

            var messages = db.Messages
                .Where(m => m.ReceiverId == uid)
                .OrderByDescending(m => m.Date)
                .ToList();

            foreach (var msg in messages)
            {
                var sender = db.Users.Find(msg.SenderId);
                msg.SenderName = sender != null ? sender.FullName : "Unknown";

                var item = db.Items.Find(msg.ItemId);
                msg.ItemTitle = item != null ? item.Title : "Deleted item";
            }

            return View(messages);
        }

        public ActionResult Sent()
        {
            int uid = CurrentUserId();

            var messages = db.Messages
                .Where(m => m.SenderId == uid)
                .OrderByDescending(m => m.Date)
                .ToList();

            foreach (var msg in messages)
            {
                var receiver = db.Users.Find(msg.ReceiverId);
                msg.ReceiverName = receiver != null ? receiver.FullName : "Unknown";

                var item = db.Items.Find(msg.ItemId);
                msg.ItemTitle = item != null ? item.Title : "Deleted item";
            }

            return View(messages);
        }

        private User ResolveItemOwner(Item item)
        {
            if (item == null) return null;
            var owner = db.Users.Find(item.UserId);
            if (owner == null && !string.IsNullOrWhiteSpace(item.ReporterEmail))
                owner = db.Users.FirstOrDefault(u => u.Email == item.ReporterEmail);
            return owner;
        }

        public ActionResult Send(int? itemId)
        {
            if (itemId == null) return RedirectToAction("Inbox");

            var item = db.Items.Find(itemId.Value);
            if (item == null) return RedirectToAction("Inbox");

            var receiver = ResolveItemOwner(item);
            if (receiver == null)
            {
                TempData["Error"] = "Could not find the owner of this item to message.";
                return RedirectToAction("Details", "Items", new { id = itemId.Value });
            }
            if (receiver.UserId == CurrentUserId())
                return RedirectToAction("Details", "Items", new { id = itemId.Value });

            ViewBag.ReceiverName = receiver.FullName;
            ViewBag.ItemId       = item.ItemId;
            ViewBag.ItemTitle    = item.Title;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Send(int itemId, string messageText)
        {
            var item = db.Items.Find(itemId);
            if (item == null)
            {
                TempData["Error"] = "Item not found.";
                return RedirectToAction("Index", "Items");
            }

            var receiver = ResolveItemOwner(item);
            if (receiver == null)
            {
                TempData["Error"] = "Could not find the owner of this item to message.";
                return RedirectToAction("Details", "Items", new { id = itemId });
            }
            if (receiver.UserId == CurrentUserId())
            {
                TempData["Error"] = "This is your own item — you can't message yourself.";
                return RedirectToAction("Details", "Items", new { id = itemId });
            }
            if (string.IsNullOrWhiteSpace(messageText))
            {
                TempData["Error"] = "Message text is required.";
                return RedirectToAction("Details", "Items", new { id = itemId });
            }
            if (messageText.Trim().Length > 2000)
            {
                TempData["Error"] = "Message cannot exceed 2000 characters.";
                return RedirectToAction("Details", "Items", new { id = itemId });
            }

            db.Messages.Add(new Message
            {
                SenderId    = CurrentUserId(),
                ReceiverId  = receiver.UserId,
                ItemId      = itemId,
                MessageText = messageText.Trim(),
                Date        = Clock.Now
            });
            db.SaveChanges();

            TempData["Success"] = "Your message was sent successfully.";
            return RedirectToAction("Details", "Items", new { id = itemId });
        }

        public ActionResult Details(int? id)
        {
            if (id == null) return RedirectToAction("Inbox");

            int uid = CurrentUserId();
            var anchor = db.Messages.Find(id.Value);

            if (anchor == null || (anchor.ReceiverId != uid && anchor.SenderId != uid))
                return RedirectToAction("Inbox");

            int otherId = anchor.SenderId == uid ? anchor.ReceiverId : anchor.SenderId;

            var thread = db.Messages
                .Where(m => m.ItemId == anchor.ItemId &&
                       ((m.SenderId == uid && m.ReceiverId == otherId) ||
                        (m.SenderId == otherId && m.ReceiverId == uid)))
                .OrderBy(m => m.Date)
                .ToList();

            var other = db.Users.Find(otherId);
            var item  = db.Items.Find(anchor.ItemId);

            ViewBag.OtherUserName = other != null ? other.FullName : "Unknown";
            ViewBag.ItemId        = anchor.ItemId;
            ViewBag.ItemTitle     = item != null ? item.Title : "Deleted item";
            ViewBag.AnchorId      = anchor.MessageId;
            ViewBag.CurrentUserId = uid;

            return View(thread);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reply(int messageId, string messageText)
        {
            int uid = CurrentUserId();
            var anchor = db.Messages.Find(messageId);

            if (anchor == null || (anchor.ReceiverId != uid && anchor.SenderId != uid))
                return RedirectToAction("Inbox");

            if (string.IsNullOrWhiteSpace(messageText))
            {
                TempData["Error"] = "Reply text is required.";
                return RedirectToAction("Details", new { id = messageId });
            }
            if (messageText.Trim().Length > 2000)
            {
                TempData["Error"] = "Reply cannot exceed 2000 characters.";
                return RedirectToAction("Details", new { id = messageId });
            }

            int otherId = anchor.SenderId == uid ? anchor.ReceiverId : anchor.SenderId;

            db.Messages.Add(new Message
            {
                SenderId    = uid,
                ReceiverId  = otherId,
                ItemId      = anchor.ItemId,
                MessageText = messageText.Trim(),
                Date        = Clock.Now
            });
            db.SaveChanges();

            TempData["Success"] = "Your reply was sent.";
            return RedirectToAction("Details", new { id = messageId });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
