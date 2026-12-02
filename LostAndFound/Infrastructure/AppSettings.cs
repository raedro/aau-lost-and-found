using System;
using System.Configuration;

namespace LostAndFound.Infrastructure
{
    /// <summary>
    /// Reads a setting from an environment variable first (how AWS Elastic Beanstalk
    /// passes "environment properties"), then from Web.config appSettings.
    /// Secrets such as DB passwords should live in the environment, never in source.
    /// </summary>
    public static class AppSettings
    {
        public static string Get(string key)
        {
            var value = Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrWhiteSpace(value))
                value = ConfigurationManager.AppSettings[key];
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
