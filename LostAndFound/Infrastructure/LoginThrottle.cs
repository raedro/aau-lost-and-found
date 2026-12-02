using System;
using System.Runtime.Caching;

namespace LostAndFound.Infrastructure
{
    /// <summary>
    /// Slows down password guessing: after MaxFailures wrong passwords for the same
    /// Student ID, that account's logins are refused for LockMinutes.
    /// (Not per IP: behind an AWS load balancer every visitor can share one IP.)
    /// In-memory, which is fine for a single-instance deployment.
    /// </summary>
    public static class LoginThrottle
    {
        private const int MaxFailures = 5;
        private const int LockMinutes = 15;

        private static readonly MemoryCache Cache = new MemoryCache("LoginThrottle");

        private class Counter { public int Failures; }

        public static bool IsLocked(string studentId) =>
            Failures("id:" + Normalize(studentId)) >= MaxFailures;

        public static void RecordFailure(string studentId) =>
            Increment("id:" + Normalize(studentId));

        public static void RecordSuccess(string studentId) =>
            Cache.Remove("id:" + Normalize(studentId));

        public static int LockoutMinutes => LockMinutes;

        private static string Normalize(string s) => (s ?? "").Trim().ToLowerInvariant();

        private static int Failures(string key) => (Cache.Get(key) as Counter)?.Failures ?? 0;

        private static void Increment(string key)
        {
            var counter = new Counter();
            var existing = Cache.AddOrGetExisting(key, counter,
                new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.UtcNow.AddMinutes(LockMinutes) }) as Counter;
            System.Threading.Interlocked.Increment(ref (existing ?? counter).Failures);
        }
    }
}
