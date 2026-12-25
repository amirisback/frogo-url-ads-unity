#if UNITY_5_3_OR_NEWER
using Frogobox.UrlAds.Engine;
using Frogobox.UrlAds.Internal;
using Frogobox.UrlAds.Model;
using Frogobox.UrlAds.Security;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Frogobox.UrlAds.UI
{
    /// <summary>
    /// Pure-Unity uGUI full-screen interstitial overlay used when running outside Android
    /// or without the native AAR. Displays the <c>Ad</c> badge, 0–5s countdown close control,
    /// platform-styled affiliate card / direct image stage, CTA button, and error state.
    /// </summary>
    public sealed class UrlInterstitialOverlayView : MonoBehaviour
    {
        private InterstitialSession _session;
        private CountdownController _countdown;
        private Text _countdownLabel;
        private Button _closeButton;
        private RawImage _mediaImage;
        private Texture2D _loadedTexture;
        private GameObject _loadingIndicator;
        private GameObject _errorPanel;
        private bool _dismissed;

        public static UrlInterstitialOverlayView Present(InterstitialSession session)
        {
            EnsureEventSystem();

            GameObject root = new GameObject("FrogoUrlAdsInterstitialOverlay");
            DontDestroyOnLoad(root);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();

            UrlInterstitialOverlayView view = root.AddComponent<UrlInterstitialOverlayView>();
            view.Bind(session);
            return view;
        }

        private void Bind(InterstitialSession session)
        {
            _session = session;
            session.MarkAttached();

            AffiliatePlatform platform = session.AdItem.Affiliate != null
                ? session.AdItem.Affiliate.Platform
                : AffiliatePlatformInfo.Detect(session.ResolvedUrl);
            AffiliateCardColors.PlatformPalette palette = AffiliateCardColors.Resolve(platform);

            // Full-screen dark backdrop
            GameObject backdrop = CreatePanel("Backdrop", transform, palette.HeroStartColor);
            StretchFull(backdrop.GetComponent<RectTransform>());

            // Media stage (for direct image or affiliate artwork)
            GameObject mediaObj = new GameObject("MediaImage");
            mediaObj.transform.SetParent(transform, false);
            _mediaImage = mediaObj.AddComponent<RawImage>();
            _mediaImage.color = new Color(1f, 1f, 1f, 0f);
            RectTransform mediaRect = mediaObj.GetComponent<RectTransform>();
            mediaRect.anchorMin = new Vector2(0.06f, 0.25f);
            mediaRect.anchorMax = new Vector2(0.94f, 0.86f);
            mediaRect.offsetMin = Vector2.zero;
            mediaRect.offsetMax = Vector2.zero;

            // Loading label
            _loadingIndicator = CreateText("Loading", transform, AffiliateCardStrings.LoadingMessage, 34, AffiliateCardColors.OnDarkSecondary, TextAnchor.MiddleCenter);
            StretchFull(_loadingIndicator.GetComponent<RectTransform>());

            // Top Chrome Bar ("Ad" badge + Countdown Close button)
            GameObject topBar = CreatePanel("TopBar", transform, new Color(0f, 0f, 0f, 0f));
            RectTransform topRect = topBar.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0f, 1f);
            topRect.anchorMax = new Vector2(1f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.sizeDelta = new Vector2(0f, 140f);
            topRect.anchoredPosition = new Vector2(0f, -24f);

            GameObject adBadgeBg = CreatePanel("AdBadge", topBar.transform, AffiliateCardColors.PillSurface);
            RectTransform badgeRect = adBadgeBg.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 0.5f);
            badgeRect.anchorMax = new Vector2(0f, 0.5f);
            badgeRect.pivot = new Vector2(0f, 0.5f);
            badgeRect.sizeDelta = new Vector2(110f, 56f);
            badgeRect.anchoredPosition = new Vector2(36f, 0f);
            CreateText("AdBadgeText", adBadgeBg.transform, AffiliateCardStrings.BadgeLabel, 26, AffiliateCardColors.OnDarkPrimary, TextAnchor.MiddleCenter);

            GameObject closeObj = CreatePanel("CloseButton", topBar.transform, AffiliateCardColors.CloseSurface);
            RectTransform closeRect = closeObj.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 0.5f);
            closeRect.anchorMax = new Vector2(1f, 0.5f);
            closeRect.pivot = new Vector2(1f, 0.5f);
            closeRect.sizeDelta = new Vector2(96f, 96f);
            closeRect.anchoredPosition = new Vector2(-36f, 0f);
            _closeButton = closeObj.AddComponent<Button>();
            _closeButton.onClick.AddListener(OnCloseClicked);
            GameObject closeTxtObj = CreateText("CloseText", closeObj.transform, "", 36, AffiliateCardColors.OnDarkPrimary, TextAnchor.MiddleCenter);
            StretchFull(closeTxtObj.GetComponent<RectTransform>());
            _countdownLabel = closeTxtObj.GetComponent<Text>();

            // Bottom Card (Title, Price/Shop meta, CTA button)
            GameObject card = CreatePanel("BottomCard", transform, AffiliateCardColors.CardSurface);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.04f, 0.03f);
            cardRect.anchorMax = new Vector2(0.96f, 0.24f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;

            string displayTitle = !string.IsNullOrWhiteSpace(session.AdItem.Title)
                ? session.AdItem.Title
                : AffiliateCardStrings.DefaultTitle;
            GameObject titleObj = CreateText("Title", card.transform, displayTitle, 38, AffiliateCardColors.OnDarkPrimary, TextAnchor.UpperLeft);
            RectTransform titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.04f, 0.52f);
            titleRect.anchorMax = new Vector2(0.96f, 0.92f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;

            string price = session.AdItem.Affiliate != null ? AffiliateCardStrings.FormatPrice(session.AdItem.Affiliate.Price) : null;
            string metaLine = price ?? UrlSanitizer.ExtractHost(session.ResolvedUrl) ?? string.Empty;
            GameObject metaObj = CreateText("Meta", card.transform, metaLine, 30, palette.AccentEndColor, TextAnchor.MiddleLeft);
            RectTransform metaRect = metaObj.GetComponent<RectTransform>();
            metaRect.anchorMin = new Vector2(0.04f, 0.34f);
            metaRect.anchorMax = new Vector2(0.96f, 0.52f);
            metaRect.offsetMin = Vector2.zero;
            metaRect.offsetMax = Vector2.zero;

            string rawCta = !string.IsNullOrWhiteSpace(session.AdItem.CtaText)
                ? session.AdItem.CtaText
                : platform.GetDefaultCtaText();
            GameObject ctaObj = CreatePanel("CtaButton", card.transform, palette.AccentColor);
            RectTransform ctaRect = ctaObj.GetComponent<RectTransform>();
            ctaRect.anchorMin = new Vector2(0.04f, 0.06f);
            ctaRect.anchorMax = new Vector2(0.96f, 0.32f);
            ctaRect.offsetMin = Vector2.zero;
            ctaRect.offsetMax = Vector2.zero;
            Button ctaBtn = ctaObj.AddComponent<Button>();
            ctaBtn.onClick.AddListener(OnCtaClicked);
            GameObject ctaTextObj = CreateText("CtaText", ctaObj.transform, AffiliateCardStrings.FormatCta(rawCta), 34, palette.CtaTextColor, TextAnchor.MiddleCenter);
            StretchFull(ctaTextObj.GetComponent<RectTransform>());

            // Error panel (hidden initially)
            _errorPanel = CreatePanel("ErrorPanel", transform, AffiliateCardColors.ErrorSurface);
            StretchFull(_errorPanel.GetComponent<RectTransform>());
            GameObject errText = CreateText("ErrorText", _errorPanel.transform, AffiliateCardStrings.ErrorTitle + "\n" + AffiliateCardStrings.ErrorSubtitle, 36, AffiliateCardColors.OnDarkPrimary, TextAnchor.MiddleCenter);
            StretchFull(errText.GetComponent<RectTransform>());
            _errorPanel.SetActive(false);

            // Start countdown
            int delaySeconds = session.ConfigSnapshot.ResolveCloseDelaySeconds(session.AdItem);
            _countdown = new CountdownController(
                onTick: OnCountdownTick,
                onUnlocked: OnCountdownUnlocked,
                clock: SystemElapsedClock.Instance,
                scheduler: null);
            _countdown.Start(delaySeconds);

            // Dispatch OnAdShowed once
            if (session.TryMarkImpressionDispatched())
            {
                session.OnShowedInternal();
                if (session.ShowCallback != null)
                {
                    MainThreadDispatcher.Post(delegate { session.ShowCallback.OnAdShowed(session.AdItem); });
                }
            }

            // Load direct image or explicit affiliate image
            string imageUrl = null;
            if (session.ResolvedContentType == AdContentType.Image)
            {
                imageUrl = session.ResolvedUrl;
            }
            else if (session.AdItem.Affiliate != null && !string.IsNullOrWhiteSpace(session.AdItem.Affiliate.ImageUrl))
            {
                imageUrl = session.AdItem.Affiliate.ImageUrl;
            }

            if (imageUrl != null)
            {
                StartCoroutine(SafeImageLoader.LoadTexture(
                    imageUrl,
                    session.ConfigSnapshot,
                    onLoaded: OnImageLoaded,
                    onError: OnImageFailed));
            }
            else
            {
                _loadingIndicator.SetActive(false);
            }
        }

        private void Update()
        {
            if (_countdown != null && !_countdown.IsUnlocked)
            {
                _countdown.Step();
            }

            if (Input.GetKeyDown(KeyCode.Escape) && _countdown != null && _countdown.IsUnlocked)
            {
                Dismiss();
            }
        }

        private void OnCountdownTick(long remainingMillis, long totalMillis)
        {
            int sec = remainingMillis <= 0L ? 0 : (int)((remainingMillis + 999L) / 1000L);
            if (_countdownLabel != null)
            {
                _countdownLabel.text = sec > 0 ? sec.ToString() : "X";
            }
            if (_closeButton != null)
            {
                _closeButton.interactable = sec == 0;
            }
        }

        private void OnCountdownUnlocked()
        {
            if (_countdownLabel != null) _countdownLabel.text = "X";
            if (_closeButton != null) _closeButton.interactable = true;
        }

        private void OnImageLoaded(Texture2D texture)
        {
            _loadedTexture = texture;
            if (_mediaImage != null)
            {
                _mediaImage.texture = texture;
                _mediaImage.color = Color.white;
            }
            if (_loadingIndicator != null) _loadingIndicator.SetActive(false);
        }

        private void OnImageFailed(string error)
        {
            if (_loadingIndicator != null) _loadingIndicator.SetActive(false);
            if (_session != null && _session.ResolvedContentType == AdContentType.Image)
            {
                if (_errorPanel != null) _errorPanel.SetActive(true);
                if (_countdown != null) _countdown.UnlockImmediately();
                if (_session.ShowCallback != null)
                {
                    UrlAdError err = new UrlAdError(UrlAdErrorCode.WebRenderError, error ?? "Failed to load image");
                    MainThreadDispatcher.Post(delegate { _session.ShowCallback.OnAdError(_session.AdItem, err); });
                }
            }
        }

        private void OnCtaClicked()
        {
            if (_session == null) return;
            string rawTarget = _session.AdItem.ClickUrl ?? _session.ResolvedUrl;
            UrlValidationResult validation = UrlSanitizer.Validate(rawTarget, _session.ConfigSnapshot);
            if (!validation.IsValid || UrlSanitizer.IsBlockedDownload(validation.NormalizedUrl, null))
            {
                if (_session.ShowCallback != null)
                {
                    UrlAdError err = new UrlAdError(
                        UrlAdErrorCode.WebRenderError,
                        "Blocked unsafe click URL: " + (validation.IsValid ? "Prohibited download URL" : validation.Reason));
                    MainThreadDispatcher.Post(delegate { _session.ShowCallback.OnAdError(_session.AdItem, err); });
                }
                return;
            }

            string targetUrl = validation.NormalizedUrl;
            if (_session.ShowCallback != null)
            {
                MainThreadDispatcher.Post(delegate { _session.ShowCallback.OnAdClicked(_session.AdItem, targetUrl); });
            }

            ClickBehavior behavior = _session.ConfigSnapshot.ResolveClickBehavior(_session.AdItem);
            if (behavior == ClickBehavior.ExternalBrowser || behavior == ClickBehavior.InAppWebView)
            {
                Application.OpenURL(targetUrl);
            }
        }

        private void OnCloseClicked()
        {
            if (_countdown != null && _countdown.IsLocked) return;
            Dismiss();
        }

        private void Dismiss()
        {
            if (_dismissed) return;
            _dismissed = true;
            if (_session != null)
            {
                UrlAdsRuntime.SessionRegistry.Remove(_session.Token);
                UrlAdsRuntime.SessionRegistry.ReleaseDisplay();
                if (_session.TryMarkDismissedDispatched())
                {
                    if (_session.IsImpressionDispatched)
                    {
                        _session.OnDismissedInternal();
                    }
                    if (_session.ShowCallback != null)
                    {
                        MainThreadDispatcher.Post(delegate { _session.ShowCallback.OnAdDismissed(_session.AdItem); });
                    }
                }
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_countdown != null) _countdown.Stop();
            if (_loadedTexture != null)
            {
                Destroy(_loadedTexture);
                _loadedTexture = null;
            }
            if (!_dismissed && _session != null)
            {
                UrlAdsRuntime.SessionRegistry.Remove(_session.Token);
                UrlAdsRuntime.SessionRegistry.ReleaseDisplay();
            }
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        private static GameObject CreateText(string name, Transform parent, string content, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.text = content;
#if UNITY_2022_2_OR_NEWER
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            StretchFull(go.GetComponent<RectTransform>());
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            if (FindFirstObjectByType<EventSystem>() != null) return;
#else
            if (FindObjectOfType<EventSystem>() != null) return;
#endif
            GameObject es = new GameObject("FrogoUrlAdsEventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }
}
#endif
