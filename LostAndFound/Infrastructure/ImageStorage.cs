using System;
using System.IO;
using System.Web;
using System.Web.Hosting;
using System.Web.Mvc;
using Amazon;
using Amazon.S3;
using Amazon.S3.Model;

namespace LostAndFound.Infrastructure
{
    public interface IImageStorage
    {
        /// <summary>Cleans and saves a validated upload; returns the value to store in Item.ImagePath.</summary>
        string Save(HttpPostedFileBase file);

        /// <summary>Turns a stored Item.ImagePath into a URL the browser can load.</summary>
        string GetUrl(UrlHelper url, string storedPath);

        /// <summary>Removes a stored image. Never throws: a leftover file is not worth failing a request.</summary>
        void Delete(string storedPath);
    }

    /// <summary>
    /// Picks the storage backend once per app:
    /// S3 when S3_BUCKET is set (production on AWS), local disk otherwise (Visual Studio).
    /// </summary>
    public static class ImageStorage
    {
        public const string DefaultImage = "~/Content/default-item.svg";

        private static readonly Lazy<IImageStorage> current = new Lazy<IImageStorage>(() =>
        {
            var bucket = AppSettings.Get("S3_BUCKET");
            return bucket != null
                ? (IImageStorage)new S3ImageStorage(bucket, AppSettings.Get("AWS_REGION"))
                : new LocalImageStorage();
        });

        public static IImageStorage Current => current.Value;

        /// <summary>For views: @ImageStorage.Url(Url, item.ImagePath)</summary>
        public static string Url(UrlHelper url, string storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath)) return url.Content(DefaultImage);
            return Current.GetUrl(url, storedPath);
        }

        internal static bool IsPng(HttpPostedFileBase file) =>
            Path.GetExtension(file.FileName).Equals(".png", StringComparison.OrdinalIgnoreCase);

        internal static string NewFileName(bool png) =>
            Guid.NewGuid().ToString("N") + (png ? ".png" : ".jpg");
    }

    public sealed class LocalImageStorage : IImageStorage
    {
        private const string VirtualFolder = "~/Content/Uploads/";

        public string Save(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return null;

            bool png = ImageStorage.IsPng(file);
            var folder = HostingEnvironment.MapPath(VirtualFolder);
            Directory.CreateDirectory(folder);
            var fileName = ImageStorage.NewFileName(png);

            using (var clean = ImageSanitizer.Process(file.InputStream, png))
            using (var fs = File.Create(Path.Combine(folder, fileName)))
                clean.CopyTo(fs);

            return VirtualFolder + fileName;
        }

        public string GetUrl(UrlHelper url, string storedPath)
        {
            // An S3 image cannot be shown when running without S3 configured.
            if (storedPath.StartsWith(S3ImageStorage.Prefix, StringComparison.Ordinal))
                return url.Content(ImageStorage.DefaultImage);
            return url.Content(storedPath);
        }

        public void Delete(string storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath) ||
                !storedPath.StartsWith(VirtualFolder, StringComparison.OrdinalIgnoreCase))
                return;

            try
            {
                // Only a bare file name inside the uploads folder, never a path someone typed.
                var name = Path.GetFileName(storedPath);
                var full = Path.Combine(HostingEnvironment.MapPath(VirtualFolder), name);
                if (File.Exists(full)) File.Delete(full);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Stores images in a private S3 bucket and serves them with short-lived pre-signed URLs,
    /// so the bucket never needs public access. On Elastic Beanstalk, credentials come from
    /// the instance profile role (needs s3:PutObject, s3:GetObject and s3:DeleteObject on items/*).
    /// </summary>
    public sealed class S3ImageStorage : IImageStorage
    {
        public const string Prefix     = "s3:";
        private const string KeyFolder = "items/";

        private readonly IAmazonS3 client;
        private readonly string bucket;

        public S3ImageStorage(string bucket, string region)
        {
            this.bucket = bucket;
            client = region != null
                ? new AmazonS3Client(RegionEndpoint.GetBySystemName(region))
                : new AmazonS3Client();
        }

        public string Save(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0) return null;

            bool png = ImageStorage.IsPng(file);
            var key = KeyFolder + ImageStorage.NewFileName(png);

            using (var clean = ImageSanitizer.Process(file.InputStream, png))
            {
                client.PutObject(new PutObjectRequest
                {
                    BucketName  = bucket,
                    Key         = key,
                    InputStream = clean,
                    ContentType = png ? "image/png" : "image/jpeg"
                });
            }
            return Prefix + key;
        }

        public string GetUrl(UrlHelper url, string storedPath)
        {
            // Images uploaded before the move to S3 still point at the local folder.
            if (!storedPath.StartsWith(Prefix, StringComparison.Ordinal))
                return url.Content(storedPath);

            return client.GetPreSignedURL(new GetPreSignedUrlRequest
            {
                BucketName = bucket,
                Key        = storedPath.Substring(Prefix.Length),
                Verb       = HttpVerb.GET,
                Expires    = DateTime.UtcNow.AddHours(1)
            });
        }

        public void Delete(string storedPath)
        {
            if (string.IsNullOrWhiteSpace(storedPath) || !storedPath.StartsWith(Prefix, StringComparison.Ordinal))
                return;

            var key = storedPath.Substring(Prefix.Length);
            if (!key.StartsWith(KeyFolder, StringComparison.Ordinal)) return;

            try
            {
                client.DeleteObject(new DeleteObjectRequest { BucketName = bucket, Key = key });
            }
            catch (AmazonS3Exception) { }
        }
    }
}
