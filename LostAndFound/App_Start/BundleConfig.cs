using System.Web.Optimization;

namespace LostAndFound
{
    public class BundleConfig
    {
        public static void RegisterBundles(BundleCollection bundles)
        {

            bundles.Add(new Bundle("~/bundles/jquery").Include(
                "~/Scripts/jquery-3.7.0.min.js"));

            bundles.Add(new Bundle("~/bundles/jqueryval").Include(
                "~/Scripts/jquery.validate.min.js",
                "~/Scripts/jquery.validate.unobtrusive.min.js"));

            bundles.Add(new Bundle("~/bundles/modernizr").Include(
                "~/Scripts/modernizr-2.8.3.js"));

            bundles.Add(new Bundle("~/bundles/bootstrap").Include(
                "~/Scripts/bootstrap.bundle.min.js"));

            bundles.Add(new Bundle("~/Content/css").Include(
                "~/Content/bootstrap.min.css",
                "~/Content/Site.css"));

            BundleTable.EnableOptimizations = false;
        }
    }
}
