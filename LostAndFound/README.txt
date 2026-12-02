=====================================================================
 AAU Lost & Found System — Complete Visual Studio Solution
 Al-Ahliyya Amman University
 ASP.NET MVC 5 · Entity Framework 6 (Code First) · Bootstrap 5
=====================================================================

HOW TO OPEN IN VISUAL STUDIO
------------------------------
1. Open Visual Studio 2022 (also works in 2019)
2. File -> Open -> Project/Solution
3. Select: LostAndFound.sln
4. Wait for NuGet packages to restore automatically (needs internet
   the first time, to download EntityFramework / MVC / etc.)

   If packages do NOT restore automatically:
   -> Tools -> NuGet Package Manager -> Package Manager Console
   -> Type: Update-Package -reinstall

   The front-end libraries (jQuery, Bootstrap 5, validation,
   Modernizr) are already included under Scripts/ and Content/,
   so no extra steps are needed for them.


SETTING UP THE DATABASE  (AUTOMATIC — nothing to do)
----------------------------------------------------
You do NOT need SSMS or to run any SQL script.

The project uses Entity Framework Code-First. The first time you run it
(F5), the application automatically:
   - Creates a LocalDB database file (App_Data\LostAndFound.mdf)
   - Creates all tables: Users, Categories, Locations, Items, Messages
   - Seeds 8 categories, 14 campus locations, and the admin account

Connection string in Web.config (name: LostAndFoundConnection) points to:
   (LocalDB)\MSSQLLocalDB  ->  App_Data\LostAndFound.mdf

OPTIONAL: a plain SQL version of the same schema/seed is still provided
under SQLScripts\CreateFullDatabase.sql if you prefer to use SSMS, but it
is NOT required.

To reset the data, just stop the app and delete the two files
App_Data\LostAndFound.mdf and App_Data\LostAndFound_log.ldf; they will be
recreated and re-seeded on the next run.


RUNNING THE APP
----------------
1. Press F5 in Visual Studio
2. Browser opens at: http://localhost:[port]/


ADMIN LOGIN
-----------
  There is no default admin password. Before the FIRST run (when the
  database is created), set an environment variable or a Web.config
  appSetting:
      ADMIN_INITIAL_PASSWORD = <a strong password>
  Optional: ADMIN_STUDENT_ID (default "admin"), ADMIN_EMAIL.
  The admin account is created once with that password (stored hashed).

  Passwords are stored as salted PBKDF2 hashes, never as plain text.
  If you have an old App_Data\LostAndFound.mdf from before this change,
  delete it (and the _log.ldf) so it is recreated with the new schema.


CONFIGURATION ON AWS (Elastic Beanstalk environment properties)
--------------------------------------------------------------
  Database (either one):
      DB_CONNECTION_STRING = full SQL Server connection string
    or the RDS_HOSTNAME / RDS_PORT / RDS_DB_NAME / RDS_USERNAME /
      RDS_PASSWORD values Elastic Beanstalk sets for an attached RDS DB.
  Images:
      S3_BUCKET  = name of a PRIVATE S3 bucket (images are served with
                   1-hour pre-signed URLs; no public access needed)
      AWS_REGION = e.g. eu-central-1
    The instance profile role needs s3:PutObject and s3:GetObject on
    arn:aws:s3:::<bucket>/items/*
  Without these settings the app uses LocalDB and Content\Uploads,
  exactly as before, so it still runs from Visual Studio with F5.


=======================================================================
 MAIN FEATURES
=======================================================================

ACCOUNTS
--------
  - Registration with University ID (Student ID), full name, email,
    and password. Student IDs must be unique.
  - Login / logout using Student ID + password.

ITEMS
-----
  - Report Lost or Found items (title, description, type, date,
    category, location, contact info, optional image).
  - Browse and filter items by Category, Location, Type, and Status.
  - Claim a Pending item (only when you are not the owner).
  - Owner / Admin can Edit or Delete an item.

IMAGE UPLOAD (real file upload)
-------------------------------
  - Upload an image from a laptop (file explorer) or a phone
    (camera / gallery) using <input type="file" name="ImageFile" />.
  - Files are saved physically under ~/Content/Uploads/ with a unique
    GUID file name; the database stores only the relative path
    (Items.ImagePath).
  - Allowed types: .jpg, .jpeg, .png (max 5 MB). Non-image files are
    rejected (extension + content-type + real image decode check).
  - If no image is uploaded, a default placeholder is shown on the
    Items list and Details pages.

INTERNAL MESSAGING
------------------
  - Send a message to an item's owner from the item Details page
    ("Send Message" button).
  - Inbox (received) and Sent message lists, plus a message Details
    page.
  - Messages are stored in the Messages table
    (MessageId, SenderId, ReceiverId, ItemId, MessageText, Date).
  - No email is used; all communication stays inside the website.

ADMIN
-----
  - Admin dashboard to review items and change their status.
  - Deleting an item also removes its related messages.


=======================================================================
 PROJECT STRUCTURE
=======================================================================
LostAndFound/
+-- App_Start/             BundleConfig, FilterConfig, RouteConfig
|
+-- Controllers/
|   +-- AccountController   Register, Login, Logout
|   +-- AdminController     Admin dashboard, ChangeStatus, DeleteItem
|   +-- HomeController      Home, About, Contact
|   +-- ItemsController     Item CRUD + Claim + image upload
|   +-- MessagesController  Inbox, Sent, Send, Details
|
+-- Models/
|   +-- LostAndFoundContext  EF6 Code First DbContext
|   +-- User, Item, Category, Location, Message
|
+-- Views/
|   +-- Account/, Admin/, Home/, Items/, Messages/, Shared/
|
+-- Content/               Site.css, bootstrap.min.css, default-item.svg
|   +-- Uploads/           uploaded item images are saved here
|
+-- Scripts/               jQuery, Bootstrap, validation, Modernizr
|
+-- SQLScripts/
|   +-- CreateFullDatabase.sql
|
+-- packages.config, Web.config, Global.asax, LostAndFound.csproj


=======================================================================
 NOTES
=======================================================================
1. Entity Framework Code First is used (no EDMX). The context name is
   LostAndFoundContext and the connection name is LostAndFoundConnection.

2. Login uses Student ID + password. See ADMIN LOGIN above.

3. The Items list has a 4-field filter (Category, Location, Type,
   Status).

4. The Claim button appears only when an item's Status is "Pending"
   and the current user is not the owner.

5. Item Details / Delete pages display Category and Location names
   (not raw IDs) via ViewBag lookups.
=====================================================================
