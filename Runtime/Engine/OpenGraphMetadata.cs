using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Frogobox.UrlAds.Engine
{
    public sealed class OpenGraphMetadata
    {
        public string Title { get; private set; }
        public string Description { get; private set; }
        public string ImageUrl { get; private set; }
        public string VideoUrl { get; private set; }
        public ReadOnlyCollection<string> ScreenshotUrls { get; private set; }

        public bool HasMedia
        {
            get
            {
                return !string.IsNullOrWhiteSpace(ImageUrl)
                    || !string.IsNullOrWhiteSpace(VideoUrl)
                    || ScreenshotUrls.Count > 0;
            }
        }

        public OpenGraphMetadata(
            string title = null,
            string description = null,
            string imageUrl = null,
            string videoUrl = null,
            IList<string> screenshotUrls = null)
        {
            Title = title;
            Description = description;
            ImageUrl = imageUrl;
            VideoUrl = videoUrl;
            ScreenshotUrls = new ReadOnlyCollection<string>(screenshotUrls ?? new string[0]);
        }
    }
}
