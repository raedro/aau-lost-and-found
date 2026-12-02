using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using LostAndFound.Infrastructure;
using LostAndFound.Models;

namespace LostAndFound
{
    public class MvcApplication : System.Web.HttpApplication
    {
        // Set FORCE_HTTPS=true once the site has an HTTPS address (CloudFront or a load balancer certificate),
        // and PUBLIC_HOST to that address (e.g. d1234abcd.cloudfront.net) so plain-HTTP visits are sent there.
        private static readonly bool ForceHttps =
            string.Equals(AppSettings.Get("FORCE_HTTPS"), "true", StringComparison.OrdinalIgnoreCase);

        private static readonly string PublicHost = AppSettings.Get("PUBLIC_HOST");

        protected void Application_Start()
        {
            MvcHandler.DisableMvcResponseHeader = true;

            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            using (var db = new LostAndFoundContext())
            {
                db.Database.Initialize(false);
            }
        }

        protected void Application_BeginRequest()
        {
            if (!ForceHttps) return;

            // On AWS, HTTPS ends at CloudFront or the load balancer, which tells us the original scheme.
            // CloudFront's header wins: a load balancer behind CloudFront would report "http".
            var proto = Request.Headers["CloudFront-Forwarded-Proto"] ?? Request.Headers["X-Forwarded-Proto"];
            bool isHttps = Request.IsSecureConnection ||
                           string.Equals(proto, "https", StringComparison.OrdinalIgnoreCase);

            if (!isHttps)
            {
                var url = "https://" + (PublicHost ?? Request.Url.Host) + Request.RawUrl;
                Response.RedirectPermanent(url, endResponse: true);
                return;
            }

            Response.AppendHeader("Strict-Transport-Security", "max-age=31536000");
        }

        protected void Application_EndRequest()
        {
            if (!ForceHttps) return;
            foreach (string name in Response.Cookies.AllKeys)
                Response.Cookies[name].Secure = true;
        }
    }
}
