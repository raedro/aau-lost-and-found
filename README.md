# AAU Lost & Found

A web application for the Al-Ahliyya Amman University community to report, find and recover lost belongings on campus.
Instead of scattered group-chat posts, students get one searchable place to post lost or found items,
message each other privately and request to claim an item, with an admin who reviews claims.

## Features

- Registration and login with Student ID
- Report lost or found items with category, campus location, date and photo
- Browse and filter by category, location, type and status
- Private in-app messaging between the finder and the owner
- Claim requests, approved or rejected by an administrator
- Admin dashboard to manage item status

## Tech stack

- ASP.NET MVC 5 on .NET Framework 4.7.2, Razor views, Bootstrap 5
- Entity Framework 6 (Code First), SQL Server
- AWS: Elastic Beanstalk (Windows/IIS), RDS for SQL Server, S3, CloudFront
- GitHub Actions for build and deployment

## Security

- Passwords stored as salted PBKDF2-SHA256 hashes
- Login throttling against password guessing
- Anti-forgery tokens on every form that changes data
- Uploaded photos are re-encoded: metadata such as GPS location is removed
- Photos kept in a private S3 bucket and served through short-lived signed URLs
- No secrets in the code: settings come from environment properties
- HTTPS with HSTS, security headers, no server version disclosure

## Running locally

1. Open `LostAndFound.sln` in Visual Studio 2022 (NuGet packages restore automatically).
2. Optional, to get an admin account: add `<add key="ADMIN_INITIAL_PASSWORD" value="..." />`
   to `<appSettings>` in `LostAndFound/Web.config` before the first run. Don't commit it.
3. Press F5. A LocalDB database is created and seeded on first run; photos are saved under `Content/Uploads`.

## Deploying

See [DEPLOY.md](DEPLOY.md). Every push to `main` is built, its views compiled, and deployed to AWS.
