using System;
using Frogobox.UrlAds.Model;

namespace Frogobox.UrlAds.Engine
{
    public sealed class ProbeResult
    {
        public bool IsSuccess { get; private set; }
        public string ResolvedUrl { get; private set; }
        public int StatusCode { get; private set; }
        public string ContentType { get; private set; }
        public UrlAdErrorCode ErrorCode { get; private set; }
        public string Message { get; private set; }
        public Exception Cause { get; private set; }

        private ProbeResult(
            bool isSuccess,
            string resolvedUrl,
            int statusCode,
            string contentType,
            UrlAdErrorCode errorCode,
            string message,
            Exception cause)
        {
            IsSuccess = isSuccess;
            ResolvedUrl = resolvedUrl;
            StatusCode = statusCode;
            ContentType = contentType;
            ErrorCode = errorCode;
            Message = message;
            Cause = cause;
        }

        public static ProbeResult Success(string resolvedUrl, int statusCode, string contentType)
        {
            return new ProbeResult(true, resolvedUrl, statusCode, contentType, UrlAdErrorCode.WebRenderError, null, null);
        }

        public static ProbeResult Failure(UrlAdErrorCode errorCode, string message, Exception cause = null)
        {
            return new ProbeResult(false, null, 0, null, errorCode, message ?? string.Empty, cause);
        }
    }

    /// <summary>
    /// Abstraction for preflight URL verification prior to interstitial presentation.
    /// </summary>
    public interface IUrlPreflightProber
    {
        ProbeResult Probe(string url, UrlAdsConfig config);
    }
}
