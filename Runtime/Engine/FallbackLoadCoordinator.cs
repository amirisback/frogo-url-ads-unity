using System;
using System.Collections.Generic;
using Frogobox.UrlAds.Model;
using Frogobox.UrlAds.Security;

namespace Frogobox.UrlAds.Engine
{
    public sealed class PreparedAd
    {
        public UrlAdItem AdItem { get; private set; }
        public string ResolvedUrl { get; private set; }
        public AdContentType ResolvedContentType { get; private set; }

        public PreparedAd(UrlAdItem adItem, string resolvedUrl, AdContentType resolvedContentType)
        {
            AdItem = adItem;
            ResolvedUrl = resolvedUrl;
            ResolvedContentType = resolvedContentType;
        }
    }

    public enum LoadOutcomeKind { Loaded, Failed, Cancelled }

    public sealed class LoadOutcome
    {
        public LoadOutcomeKind Kind { get; private set; }
        public PreparedAd PreparedAd { get; private set; }
        public UrlAdError Error { get; private set; }

        private LoadOutcome(LoadOutcomeKind kind, PreparedAd preparedAd, UrlAdError error)
        {
            Kind = kind;
            PreparedAd = preparedAd;
            Error = error;
        }

        public static LoadOutcome Loaded(PreparedAd ad)
        {
            return new LoadOutcome(LoadOutcomeKind.Loaded, ad, null);
        }

        public static LoadOutcome Failed(UrlAdError error)
        {
            return new LoadOutcome(LoadOutcomeKind.Failed, null, error);
        }

        public static readonly LoadOutcome Cancelled = new LoadOutcome(LoadOutcomeKind.Cancelled, null, null);
    }

    /// <summary>
    /// Coordinator pairing <see cref="AdRotationEngine"/> with <see cref="IUrlPreflightProber"/>
    /// and <see cref="IHostResolver"/> to perform non-repeating fallback retries up to
    /// <see cref="UrlAdsConfig.MaxFallbackAttempts"/>.
    /// </summary>
    public sealed class FallbackLoadCoordinator
    {
        private readonly AdRotationEngine _rotationEngine;
        private readonly IUrlPreflightProber _prober;
        private readonly IHostResolver _hostResolver;

        public FallbackLoadCoordinator(
            AdRotationEngine rotationEngine,
            IUrlPreflightProber prober,
            IHostResolver hostResolver)
        {
            _rotationEngine = rotationEngine;
            _prober = prober;
            _hostResolver = hostResolver;
        }

        public LoadOutcome ExecuteLoad(
            IList<UrlAdItem> pool,
            UrlAdsConfig config,
            Func<bool> isCancelled = null)
        {
            Func<bool> checkCancelled = isCancelled ?? delegate { return false; };

            if (pool == null || pool.Count == 0)
            {
                return LoadOutcome.Failed(
                    new UrlAdError(
                        UrlAdErrorCode.EmptyOrInvalidSources,
                        "No valid ad URLs available in the source pool"));
            }

            int maxAttempts = 1 + config.MaxFallbackAttempts;
            HashSet<string> triedIds = new HashSet<string>(StringComparer.Ordinal);
            List<ProbeResult> failures = new List<ProbeResult>();

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                if (checkCancelled()) return LoadOutcome.Cancelled;

                UrlAdItem candidate = _rotationEngine.SelectNext(pool, config.RotationStrategy, triedIds);
                if (candidate == null) break;

                triedIds.Add(candidate.Id);

                bool shouldRenderAsAffiliateCard = candidate.ContentType == AdContentType.AffiliateCard
                    || (candidate.ContentType == AdContentType.Auto
                        && (candidate.Affiliate != null
                            || AffiliatePlatformInfo.Detect(candidate.Url) != AffiliatePlatform.Other));

                if (shouldRenderAsAffiliateCard)
                {
                    UrlValidationResult check = UrlSanitizer.Validate(candidate.Url, config);
                    if (check.IsValid)
                    {
                        bool reachable = _hostResolver.CanResolve(check.Host);
                        if (checkCancelled()) return LoadOutcome.Cancelled;
                        if (!reachable)
                        {
                            failures.Add(ProbeResult.Failure(UrlAdErrorCode.NetworkUnavailable, "Unable to resolve ad host"));
                            continue;
                        }
                        return LoadOutcome.Loaded(
                            new PreparedAd(candidate, check.NormalizedUrl, AdContentType.AffiliateCard));
                    }

                    failures.Add(ProbeResult.Failure(UrlAdErrorCode.EmptyOrInvalidSources, check.Reason));
                    continue;
                }

                UrlAdsLogger.Debug(
                    "Attempt " + attempt + "/" + maxAttempts + " probing id=" + candidate.Id
                    + " url=" + UrlSanitizer.RedactForLogging(candidate.Url));

                ProbeResult result = _prober.Probe(candidate.Url, config);
                if (result.IsSuccess)
                {
                    if (checkCancelled()) return LoadOutcome.Cancelled;
                    AdContentType resolvedType = ResolveContentType(
                        candidate.ContentType,
                        result.ResolvedUrl,
                        result.ContentType,
                        candidate.Affiliate != null);
                    return LoadOutcome.Loaded(new PreparedAd(candidate, result.ResolvedUrl, resolvedType));
                }

                if (checkCancelled()) return LoadOutcome.Cancelled;
                UrlAdsLogger.Warn(
                    "Attempt " + attempt + " failed for id=" + candidate.Id + ": [" + result.ErrorCode + "] " + result.Message,
                    result.Cause);
                failures.Add(result);
            }

            if (checkCancelled()) return LoadOutcome.Cancelled;

            if (failures.Count == 0)
            {
                return LoadOutcome.Failed(
                    new UrlAdError(UrlAdErrorCode.EmptyOrInvalidSources, "No eligible ad candidates available"));
            }

            ProbeResult lastFailure = failures[failures.Count - 1];
            bool allNetworkUnavailable = true;
            for (int i = 0; i < failures.Count; i++)
            {
                if (failures[i].ErrorCode != UrlAdErrorCode.NetworkUnavailable)
                {
                    allNetworkUnavailable = false;
                    break;
                }
            }

            UrlAdErrorCode finalCode;
            if (failures.Count == 1 && lastFailure.ErrorCode == UrlAdErrorCode.LoadTimeout)
            {
                finalCode = UrlAdErrorCode.LoadTimeout;
            }
            else if (allNetworkUnavailable)
            {
                finalCode = UrlAdErrorCode.NetworkUnavailable;
            }
            else if (failures.Count > 1 || config.MaxFallbackAttempts > 0)
            {
                finalCode = UrlAdErrorCode.AllFallbacksFailed;
            }
            else
            {
                finalCode = lastFailure.ErrorCode;
            }

            return LoadOutcome.Failed(
                new UrlAdError(
                    finalCode,
                    "Failed to load ad after " + failures.Count + " attempt(s): " + lastFailure.Message,
                    lastFailure.Cause));
        }

        public AdContentType ResolveContentType(
            AdContentType declaredType,
            string resolvedUrl,
            string httpContentType,
            bool hasAffiliateMetadata = false)
        {
            switch (declaredType)
            {
                case AdContentType.Image: return AdContentType.Image;
                case AdContentType.WebPage: return AdContentType.WebPage;
                case AdContentType.AffiliateCard: return AdContentType.AffiliateCard;
                case AdContentType.Video: return AdContentType.Video;
                default:
                    if (hasAffiliateMetadata) return AdContentType.AffiliateCard;
                    if (UrlSanitizer.IsImageContentType(httpContentType) || UrlSanitizer.IsLikelyImageUrl(resolvedUrl))
                    {
                        return AdContentType.Image;
                    }
                    return AdContentType.WebPage;
            }
        }
    }
}
