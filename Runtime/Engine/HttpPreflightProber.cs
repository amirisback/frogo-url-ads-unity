using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using Frogobox.UrlAds.Model;
using Frogobox.UrlAds.Security;

namespace Frogobox.UrlAds.Engine
{
    /// <summary>
    /// Zero-dependency HTTP preflight prober backed by <see cref="HttpWebRequest"/>.
    /// Disables automatic redirects and validates every redirect hop (up to <see cref="UrlSanitizer.MaxRedirectHops"/>)
    /// against <see cref="UrlSanitizer"/>. Uses <c>HEAD</c> with a single <c>GET Range: bytes=0-0</c>
    /// fallback for servers that reject <c>HEAD</c> with HTTP 403, 405, or 501.
    /// </summary>
    public sealed class HttpPreflightProber : IUrlPreflightProber
    {
        private readonly IUrlAdsClock _clock;

        public HttpPreflightProber(IUrlAdsClock clock = null)
        {
            _clock = clock ?? SystemElapsedClock.Instance;
        }

        public ProbeResult Probe(string url, UrlAdsConfig config)
        {
            UrlValidationResult initialCheck = UrlSanitizer.Validate(url, config);
            if (!initialCheck.IsValid)
            {
                return ProbeResult.Failure(UrlAdErrorCode.EmptyOrInvalidSources, initialCheck.Reason);
            }

            if (UrlSanitizer.IsBlockedDownload(initialCheck.NormalizedUrl, null))
            {
                UrlAdsLogger.Warn("Blocked preflight download URL: " + UrlSanitizer.RedactForLogging(initialCheck.NormalizedUrl));
                return ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "Blocked prohibited executable/archive download URL");
            }

            long deadlineMs = _clock.ElapsedRealtimeMillis() + config.LoadTimeoutMillis;
            string currentUrl = initialCheck.NormalizedUrl;

            for (int hop = 0; hop <= UrlSanitizer.MaxRedirectHops; hop++)
            {
                long remaining = deadlineMs - _clock.ElapsedRealtimeMillis();
                if (remaining <= 0L)
                {
                    return ProbeResult.Failure(
                        UrlAdErrorCode.LoadTimeout,
                        "Preflight probe timed out after " + config.LoadTimeoutMillis + "ms");
                }

                HopOutcome headResult = ExecuteSingleRequest(currentUrl, (int)Math.Min(remaining, int.MaxValue), false);
                HopOutcome resolvedStep = headResult;

                if (headResult.Kind == HopKind.RetryWithGet)
                {
                    long retryRemaining = deadlineMs - _clock.ElapsedRealtimeMillis();
                    if (retryRemaining <= 0L)
                    {
                        return ProbeResult.Failure(UrlAdErrorCode.LoadTimeout, "Preflight fallback GET timed out");
                    }
                    resolvedStep = ExecuteSingleRequest(currentUrl, (int)Math.Min(retryRemaining, int.MaxValue), true);
                }

                if (resolvedStep.Kind == HopKind.Success)
                {
                    if (UrlSanitizer.IsBlockedDownload(currentUrl, resolvedStep.ContentType))
                    {
                        UrlAdsLogger.Warn(
                            "Blocked preflight download response (mime=" + (resolvedStep.ContentType ?? string.Empty) + "): "
                            + UrlSanitizer.RedactForLogging(currentUrl));
                        return ProbeResult.Failure(
                            UrlAdErrorCode.WebRenderError,
                            "Blocked prohibited download Content-Type: " + (resolvedStep.ContentType ?? string.Empty));
                    }
                    return ProbeResult.Success(currentUrl, resolvedStep.StatusCode, resolvedStep.ContentType);
                }

                if (resolvedStep.Kind == HopKind.Redirect)
                {
                    if (hop >= UrlSanitizer.MaxRedirectHops)
                    {
                        return ProbeResult.Failure(
                            UrlAdErrorCode.WebRenderError,
                            "Redirect limit (" + UrlSanitizer.MaxRedirectHops + ") exceeded");
                    }

                    ProbeResult redirectFailure;
                    string nextUrl = ResolveAndValidateRedirect(currentUrl, resolvedStep.Location, config, out redirectFailure);
                    if (nextUrl == null) return redirectFailure;
                    currentUrl = nextUrl;
                    continue;
                }

                if (resolvedStep.Kind == HopKind.RetryWithGet)
                {
                    return ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "HTTP 405/501 returned on GET probe");
                }

                return resolvedStep.Failure;
            }

            return ProbeResult.Failure(
                UrlAdErrorCode.WebRenderError,
                "Redirect limit (" + UrlSanitizer.MaxRedirectHops + ") exceeded");
        }

        private static string ResolveAndValidateRedirect(
            string currentUrl,
            string locationHeader,
            UrlAdsConfig config,
            out ProbeResult failure)
        {
            failure = null;
            if (string.IsNullOrWhiteSpace(locationHeader))
            {
                failure = ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "Redirect response missing Location header");
                return null;
            }

            Uri baseUri;
            Uri resolvedUri;
            if (!Uri.TryCreate(currentUrl, UriKind.Absolute, out baseUri)
                || !Uri.TryCreate(baseUri, locationHeader.Trim(), out resolvedUri))
            {
                failure = ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "Malformed redirect Location header");
                return null;
            }

            UrlValidationResult check = UrlSanitizer.Validate(resolvedUri.AbsoluteUri, config);
            if (!check.IsValid)
            {
                UrlAdsLogger.Warn(
                    "Blocked preflight redirect to " + UrlSanitizer.RedactForLogging(resolvedUri.AbsoluteUri) + ": " + check.Reason);
                failure = ProbeResult.Failure(
                    UrlAdErrorCode.WebRenderError,
                    "Redirect rejected by security policy: " + check.Reason);
                return null;
            }

            if (UrlSanitizer.IsBlockedDownload(check.NormalizedUrl, null))
            {
                UrlAdsLogger.Warn(
                    "Blocked preflight redirect to executable/archive URL: " + UrlSanitizer.RedactForLogging(check.NormalizedUrl));
                failure = ProbeResult.Failure(
                    UrlAdErrorCode.WebRenderError,
                    "Redirect rejected: prohibited executable/archive download URL");
                return null;
            }

            return check.NormalizedUrl;
        }

        private static HopOutcome ExecuteSingleRequest(string urlString, int timeoutMs, bool useGetRange)
        {
            try
            {
                Uri targetUri;
                if (!Uri.TryCreate(urlString, UriKind.Absolute, out targetUri))
                {
                    return HopOutcome.FromError(ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "Malformed URL during preflight"));
                }

                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(targetUri);
                request.AllowAutoRedirect = false;
                request.Timeout = timeoutMs;
                request.ReadWriteTimeout = timeoutMs;
                request.Method = useGetRange ? "GET" : "HEAD";
                if (useGetRange)
                {
                    request.AddRange(0, 0);
                }
                request.Accept = "text/html,image/*;q=0.9,*/*;q=0.8";

                HttpWebResponse response = null;
                try
                {
                    response = (HttpWebResponse)request.GetResponse();
                }
                catch (WebException wex)
                {
                    HttpWebResponse errResp = wex.Response as HttpWebResponse;
                    if (errResp != null)
                    {
                        response = errResp;
                    }
                    else
                    {
                        return MapWebException(wex, urlString, timeoutMs);
                    }
                }

                using (response)
                {
                    int statusCode = (int)response.StatusCode;
                    string contentType = response.ContentType;
                    string location = response.Headers["Location"];

                    if (statusCode >= 200 && statusCode <= 299)
                    {
                        return HopOutcome.FromSuccess(statusCode, contentType);
                    }
                    if (IsRedirectStatus(statusCode))
                    {
                        return HopOutcome.FromRedirect(location);
                    }
                    if (!useGetRange && (statusCode == 405 || statusCode == 501 || statusCode == 403))
                    {
                        return HopOutcome.FromRetry();
                    }

                    return HopOutcome.FromError(
                        ProbeResult.Failure(
                            UrlAdErrorCode.WebRenderError,
                            "HTTP " + statusCode + " while probing " + UrlSanitizer.RedactForLogging(urlString)));
                }
            }
            catch (AuthenticationException ex)
            {
                return HopOutcome.FromError(
                    ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "TLS/SSL verification failed during preflight", ex));
            }
            catch (IOException ex)
            {
                return HopOutcome.FromError(
                    ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "I/O error during preflight: " + ex.Message, ex));
            }
            catch (Exception ex)
            {
                return HopOutcome.FromError(
                    ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "Error during preflight: " + ex.Message, ex));
            }
        }

        private static HopOutcome MapWebException(WebException ex, string urlString, int timeoutMs)
        {
            if (ex.Status == WebExceptionStatus.Timeout)
            {
                return HopOutcome.FromError(
                    ProbeResult.Failure(UrlAdErrorCode.LoadTimeout, "Preflight timed out after " + timeoutMs + "ms", ex));
            }
            if (ex.Status == WebExceptionStatus.TrustFailure || ex.Status == WebExceptionStatus.SecureChannelFailure)
            {
                return HopOutcome.FromError(
                    ProbeResult.Failure(UrlAdErrorCode.WebRenderError, "TLS/SSL verification failed during preflight", ex));
            }
            if (ex.Status == WebExceptionStatus.NameResolutionFailure)
            {
                return HopOutcome.FromError(
                    ProbeResult.Failure(UrlAdErrorCode.NetworkUnavailable, "Unable to resolve ad host", ex));
            }
            if (ex.Status == WebExceptionStatus.ConnectFailure
                || ex.Status == WebExceptionStatus.ConnectionClosed
                || ex.InnerException is SocketException)
            {
                return HopOutcome.FromError(
                    ProbeResult.Failure(UrlAdErrorCode.NetworkUnavailable, "Unable to connect to ad server", ex));
            }
            return HopOutcome.FromError(
                ProbeResult.Failure(
                    UrlAdErrorCode.WebRenderError,
                    "Network error during preflight " + UrlSanitizer.RedactForLogging(urlString) + ": " + ex.Message,
                    ex));
        }

        private static bool IsRedirectStatus(int statusCode)
        {
            return statusCode == 301 || statusCode == 302 || statusCode == 303 || statusCode == 307 || statusCode == 308;
        }

        private enum HopKind { Success, Redirect, RetryWithGet, Error }

        private sealed class HopOutcome
        {
            public HopKind Kind;
            public int StatusCode;
            public string ContentType;
            public string Location;
            public ProbeResult Failure;

            public static HopOutcome FromSuccess(int statusCode, string contentType)
            {
                return new HopOutcome { Kind = HopKind.Success, StatusCode = statusCode, ContentType = contentType };
            }

            public static HopOutcome FromRedirect(string location)
            {
                return new HopOutcome { Kind = HopKind.Redirect, Location = location };
            }

            public static HopOutcome FromRetry()
            {
                return new HopOutcome { Kind = HopKind.RetryWithGet };
            }

            public static HopOutcome FromError(ProbeResult failure)
            {
                return new HopOutcome { Kind = HopKind.Error, Failure = failure };
            }
        }
    }
}
