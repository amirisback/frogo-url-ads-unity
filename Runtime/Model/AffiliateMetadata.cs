using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Frogobox.UrlAds.Model
{
    /// <summary>
    /// End-user-safe display metadata for a native affiliate product card.
    /// Private publisher metrics (such as commission rates or amounts) are intentionally excluded.
    /// </summary>
    public sealed class AffiliateMetadata
    {
        public AffiliatePlatform Platform { get; private set; }
        public string ProductId { get; private set; }
        public string Price { get; private set; }
        public string SoldCount { get; private set; }
        public string ShopName { get; private set; }
        public string ImageUrl { get; private set; }
        public string VideoUrl { get; private set; }
        public string ProductPageUrl { get; private set; }
        public ReadOnlyCollection<string> GalleryUrls { get; private set; }

        public AffiliateMetadata(
            AffiliatePlatform platform,
            string productId = null,
            string price = null,
            string soldCount = null,
            string shopName = null,
            string imageUrl = null,
            string videoUrl = null,
            string productPageUrl = null,
            IEnumerable<string> galleryUrls = null)
        {
            Platform = platform;
            ProductId = productId;
            Price = price;
            SoldCount = soldCount;
            ShopName = shopName;
            ImageUrl = imageUrl;
            VideoUrl = videoUrl;
            ProductPageUrl = productPageUrl;

            List<string> gallery = new List<string>();
            if (galleryUrls != null)
            {
                foreach (string u in galleryUrls)
                {
                    if (u != null) gallery.Add(u);
                }
            }
            GalleryUrls = new ReadOnlyCollection<string>(gallery);
        }

        public AffiliateMetadata Copy(
            AffiliatePlatform? platform = null,
            string productId = null,
            string price = null,
            string soldCount = null,
            string shopName = null,
            string imageUrl = null,
            string videoUrl = null,
            string productPageUrl = null,
            IEnumerable<string> galleryUrls = null,
            bool overrideImageUrl = false,
            bool overrideVideoUrl = false,
            bool overrideProductPageUrl = false)
        {
            return new AffiliateMetadata(
                platform: platform.HasValue ? platform.Value : Platform,
                productId: productId ?? ProductId,
                price: price ?? Price,
                soldCount: soldCount ?? SoldCount,
                shopName: shopName ?? ShopName,
                imageUrl: overrideImageUrl ? imageUrl : (imageUrl ?? ImageUrl),
                videoUrl: overrideVideoUrl ? videoUrl : (videoUrl ?? VideoUrl),
                productPageUrl: overrideProductPageUrl ? productPageUrl : (productPageUrl ?? ProductPageUrl),
                galleryUrls: galleryUrls ?? GalleryUrls);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj)) return true;
            AffiliateMetadata other = obj as AffiliateMetadata;
            if (other == null) return false;
            if (Platform != other.Platform
                || !string.Equals(ProductId, other.ProductId, StringComparison.Ordinal)
                || !string.Equals(Price, other.Price, StringComparison.Ordinal)
                || !string.Equals(SoldCount, other.SoldCount, StringComparison.Ordinal)
                || !string.Equals(ShopName, other.ShopName, StringComparison.Ordinal)
                || !string.Equals(ImageUrl, other.ImageUrl, StringComparison.Ordinal)
                || !string.Equals(VideoUrl, other.VideoUrl, StringComparison.Ordinal)
                || !string.Equals(ProductPageUrl, other.ProductPageUrl, StringComparison.Ordinal)
                || GalleryUrls.Count != other.GalleryUrls.Count)
            {
                return false;
            }
            for (int i = 0; i < GalleryUrls.Count; i++)
            {
                if (!string.Equals(GalleryUrls[i], other.GalleryUrls[i], StringComparison.Ordinal)) return false;
            }
            return true;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int result = (int)Platform;
                result = 31 * result + (ProductId != null ? ProductId.GetHashCode() : 0);
                result = 31 * result + (Price != null ? Price.GetHashCode() : 0);
                result = 31 * result + (SoldCount != null ? SoldCount.GetHashCode() : 0);
                result = 31 * result + (ShopName != null ? ShopName.GetHashCode() : 0);
                result = 31 * result + (ImageUrl != null ? ImageUrl.GetHashCode() : 0);
                result = 31 * result + (VideoUrl != null ? VideoUrl.GetHashCode() : 0);
                result = 31 * result + (ProductPageUrl != null ? ProductPageUrl.GetHashCode() : 0);
                for (int i = 0; i < GalleryUrls.Count; i++)
                {
                    result = 31 * result + GalleryUrls[i].GetHashCode();
                }
                return result;
            }
        }

        public override string ToString()
        {
            return "AffiliateMetadata(Platform=" + Platform
                + ", ProductId=" + ProductId
                + ", Price=" + Price
                + ", SoldCount=" + SoldCount
                + ", ShopName=" + ShopName
                + ", HasImage=" + !string.IsNullOrWhiteSpace(ImageUrl)
                + ", HasVideo=" + !string.IsNullOrWhiteSpace(VideoUrl)
                + ", HasProductPageUrl=" + !string.IsNullOrWhiteSpace(ProductPageUrl)
                + ", GalleryCount=" + GalleryUrls.Count + ")";
        }

        /// <summary>Fluent builder for <see cref="AffiliateMetadata"/>.</summary>
        public sealed class Builder
        {
            private readonly AffiliatePlatform _platform;
            private string _productId;
            private string _price;
            private string _soldCount;
            private string _shopName;
            private string _imageUrl;
            private string _videoUrl;
            private string _productPageUrl;
            private List<string> _galleryUrls = new List<string>();

            public Builder(AffiliatePlatform platform)
            {
                _platform = platform;
            }

            public Builder ProductId(string value) { _productId = value; return this; }
            public Builder Price(string value) { _price = value; return this; }
            public Builder SoldCount(string value) { _soldCount = value; return this; }
            public Builder ShopName(string value) { _shopName = value; return this; }
            public Builder ImageUrl(string value) { _imageUrl = value; return this; }
            public Builder VideoUrl(string value) { _videoUrl = value; return this; }
            public Builder ProductPageUrl(string value) { _productPageUrl = value; return this; }

            public Builder GalleryUrls(IEnumerable<string> urls)
            {
                _galleryUrls = new List<string>();
                if (urls != null)
                {
                    foreach (string u in urls)
                    {
                        if (!string.IsNullOrWhiteSpace(u)) _galleryUrls.Add(u.Trim());
                    }
                }
                return this;
            }

            public AffiliateMetadata Build()
            {
                return new AffiliateMetadata(
                    platform: _platform,
                    productId: NullIfBlank(_productId),
                    price: NullIfBlank(_price),
                    soldCount: NullIfBlank(_soldCount),
                    shopName: NullIfBlank(_shopName),
                    imageUrl: NullIfBlank(_imageUrl),
                    videoUrl: NullIfBlank(_videoUrl),
                    productPageUrl: NullIfBlank(_productPageUrl),
                    galleryUrls: _galleryUrls);
            }

            private static string NullIfBlank(string value)
            {
                return string.IsNullOrWhiteSpace(value) ? null : value;
            }
        }
    }
}
