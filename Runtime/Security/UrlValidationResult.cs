namespace Frogobox.UrlAds.Security
{
    /// <summary>
    /// Outcome of validating a URL through <see cref="UrlSanitizer"/>.
    /// </summary>
    public sealed class UrlValidationResult
    {
        public bool IsValid { get; private set; }
        public string NormalizedUrl { get; private set; }
        public string Scheme { get; private set; }
        public string Host { get; private set; }
        public string Reason { get; private set; }

        private UrlValidationResult(bool isValid, string normalizedUrl, string scheme, string host, string reason)
        {
            IsValid = isValid;
            NormalizedUrl = normalizedUrl;
            Scheme = scheme;
            Host = host;
            Reason = reason;
        }

        public static UrlValidationResult Valid(string normalizedUrl, string scheme, string host)
        {
            return new UrlValidationResult(true, normalizedUrl, scheme, host, null);
        }

        public static UrlValidationResult Invalid(string reason)
        {
            return new UrlValidationResult(false, null, null, null, reason ?? "Invalid URL");
        }
    }
}
