#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using Frogobox.UrlAds.Model;
using Frogobox.UrlAds.Security;
using UnityEngine;
using UnityEngine.Networking;

namespace Frogobox.UrlAds.UI
{
    /// <summary>
    /// Bounded Unity texture loader mirroring <c>SafeImageLoader.kt</c>.
    /// Validates every URL via <see cref="UrlSanitizer"/> and rejects non-image Content-Types
    /// or payloads exceeding 2 MB.
    /// </summary>
    public static class SafeImageLoader
    {
        private const int MaxImageBytes = 2 * 1024 * 1024;
        private const int TimeoutSeconds = 8;

        public static IEnumerator LoadTexture(
            string rawUrl,
            UrlAdsConfig config,
            Action<Texture2D> onLoaded,
            Action<string> onError = null)
        {
            UrlValidationResult check = UrlSanitizer.Validate(rawUrl, config);
            if (!check.IsValid)
            {
                if (onError != null) onError(check.Reason);
                yield break;
            }

            using (UnityWebRequest request = UnityWebRequest.Get(check.NormalizedUrl))
            {
                request.redirectLimit = 3;
                request.timeout = TimeoutSeconds;
                request.SetRequestHeader("Accept", "image/webp,image/png,image/jpeg,image/*;q=0.8");

                yield return request.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
                if (request.result != UnityWebRequest.Result.Success)
#else
                if (request.isNetworkError || request.isHttpError)
#endif
                {
                    if (onError != null) onError(request.error);
                    yield break;
                }

                string contentType = request.GetResponseHeader("Content-Type");
                if (!string.IsNullOrEmpty(contentType) && !UrlSanitizer.IsImageContentType(contentType))
                {
                    if (onError != null) onError("Disallowed non-image Content-Type: " + contentType);
                    yield break;
                }

                byte[] data = request.downloadHandler.data;
                if (data == null || data.Length == 0 || data.Length > MaxImageBytes)
                {
                    if (onError != null) onError("Image payload missing or exceeds 2 MB limit");
                    yield break;
                }

                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (texture.LoadImage(data))
                {
                    if (onLoaded != null) onLoaded(texture);
                }
                else
                {
                    UnityEngine.Object.Destroy(texture);
                    if (onError != null) onError("Failed to decode image bytes");
                }
            }
        }
    }
}
#endif
