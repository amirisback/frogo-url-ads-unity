namespace Frogobox.UrlAds.Model
{
    /// <summary>
    /// Structured error codes surfaced by <see cref="UrlAdError"/>.
    /// </summary>
    public enum UrlAdErrorCode
    {
        NotInitialized,
        EmptyOrInvalidSources,
        NetworkUnavailable,
        LoadTimeout,
        WebRenderError,
        AllFallbacksFailed,
        FrequencyCapped,
        AdNotReady,
        InvalidActivityState,
        AlreadyShowing
    }
}
