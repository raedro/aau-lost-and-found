# Deploying to AWS

The GitHub Actions workflow (`.github/workflows/deploy.yml`) builds the site on every push.
Once the AWS side below exists, every push to `main` is deployed to Elastic Beanstalk automatically.

```
GitHub push ──► GitHub Actions (build + compile views + package)
                     │  (signs in to AWS with a short-lived role, no stored keys)
                     ▼
CloudFront (HTTPS) ──► Elastic Beanstalk: Windows / IIS (1 instance)
                              ├──► RDS: SQL Server Express (database)
                              └──► S3: private bucket (item photos)
```

Pick **one region** for everything (e.g. `eu-central-1`, Frankfurt, close to Jordan).

---

## 1. S3 bucket for photos

S3 → **Create bucket**
- Name: e.g. `aau-lostfound-images-<something-unique>`
- Keep **Block all public access ON** (photos are served with temporary signed links).

## 2. Database (RDS)

RDS → **Create database**
- Engine: **Microsoft SQL Server**, edition **Express**
- Template: **Free tier**, instance `db.t3.micro`
- Master username / password: choose them (keep them for step 4)
- Public access: **No**
- After it is created, note the **Endpoint**.

## 3. Elastic Beanstalk environment

Elastic Beanstalk → **Create application**
- Application name: `aau-lost-and-found`
- Environment name: `aau-lost-and-found-prod`
- Platform: **.NET on Windows Server** (IIS)
- Application code: **Sample application** (GitHub replaces it on the first deploy)
- Presets: **Single instance (free tier eligible)**.
  Keep it at one instance: logins are stored in server memory.
- Service role / EC2 instance profile: let the console create the defaults.

Then allow the website to reach the database:
EC2 → Security Groups → the **RDS** security group → **Inbound rules** → add
`MSSQL (1433)` with source = the Elastic Beanstalk **instance** security group.

Give the website access to the photo bucket:
IAM → Roles → `aws-elasticbeanstalk-ec2-role` → **Add permissions → Create inline policy** (JSON):

```json
{
  "Version": "2012-10-17",
  "Statement": [{
    "Effect": "Allow",
    "Action": ["s3:PutObject", "s3:GetObject", "s3:DeleteObject"],
    "Resource": "arn:aws:s3:::YOUR-BUCKET-NAME/items/*"
  }]
}
```

## 4. Environment properties (settings and secrets)

Elastic Beanstalk → your environment → **Configuration → Updates, monitoring and logging → Environment properties**:

| Name | Value |
|---|---|
| `RDS_HOSTNAME` | the RDS endpoint |
| `RDS_PORT` | `1433` |
| `RDS_DB_NAME` | `LostAndFound` |
| `RDS_USERNAME` | RDS master username |
| `RDS_PASSWORD` | RDS master password |
| `ADMIN_INITIAL_PASSWORD` | a strong password for the admin account |
| `S3_BUCKET` | the bucket name from step 1 |
| `AWS_REGION` | your region, e.g. `eu-central-1` |

The database tables, categories, campus locations and the admin account are created
automatically on first start. Log in as Student ID `admin` with `ADMIN_INITIAL_PASSWORD`.
You can remove `ADMIN_INITIAL_PASSWORD` afterwards; it is only used when the database is first created.

## 5. Let GitHub deploy (no AWS keys stored in GitHub)

**a. Trust GitHub** — IAM → Identity providers → **Add provider**
- Type: OpenID Connect
- Provider URL: `https://token.actions.githubusercontent.com`
- Audience: `sts.amazonaws.com`

**b. Deploy role** — IAM → Roles → **Create role** → Web identity → that provider, audience `sts.amazonaws.com`.
- Attach the AWS managed policy **AdministratorAccess-AWSElasticBeanstalk**.
- Name it e.g. `github-deploy-lost-and-found`.
- Edit its **Trust policy** so only this repository's `production` environment can use it:

```json
{
  "Version": "2012-10-17",
  "Statement": [{
    "Effect": "Allow",
    "Principal": { "Federated": "arn:aws:iam::YOUR-ACCOUNT-ID:oidc-provider/token.actions.githubusercontent.com" },
    "Action": "sts:AssumeRoleWithWebIdentity",
    "Condition": {
      "StringEquals": {
        "token.actions.githubusercontent.com:aud": "sts.amazonaws.com",
        "token.actions.githubusercontent.com:sub": "repo:YOUR-GITHUB-USER/YOUR-REPO:environment:production"
      }
    }
  }]
}
```

**c. GitHub settings** — repository → Settings:
- **Environments** → New environment → `production`
- **Secrets and variables → Actions**
  - Secret `AWS_DEPLOY_ROLE_ARN` = the role ARN
  - Variables: `AWS_REGION`, `EB_APPLICATION_NAME` (`aau-lost-and-found`), `EB_ENVIRONMENT_NAME` (`aau-lost-and-found-prod`)

Push to `main` (or Actions → **Build and deploy** → Run workflow). The job ends green only if
the environment reports healthy.

## 6. HTTPS with CloudFront (free `*.cloudfront.net` address)

The Elastic Beanstalk address is HTTP only. Passwords must not travel over plain HTTP, so put CloudFront in front:

CloudFront → **Create distribution**
- Origin domain: the Elastic Beanstalk URL (`xxx.elasticbeanstalk.com`), protocol **HTTP only**
- Viewer protocol policy: **Redirect HTTP to HTTPS**
- Allowed HTTP methods: **GET, HEAD, OPTIONS, PUT, POST, PATCH, DELETE**
- Cache policy: **CachingDisabled**
- Origin request policy: **AllViewerAndCloudFrontHeaders-2022-06**

When it is deployed, add two more environment properties:

| Name | Value |
|---|---|
| `FORCE_HTTPS` | `true` |
| `PUBLIC_HOST` | your `dxxxxxxxx.cloudfront.net` domain |

Share the `https://dxxxxxxxx.cloudfront.net` address. Visiting the plain Elastic Beanstalk URL redirects there.

## Costs

New AWS accounts get free-tier usage or credits that cover a setup this small (one small EC2 instance,
a `db.t3.micro` SQL Server Express database, light S3/CloudFront use). The exact offer changes, so check
the AWS Free Tier page for your account. Set a **billing alarm** (Billing → Budgets → zero-spend budget) so you are told
before anything is charged. To stop all charges, terminate the environment and delete the RDS database.
