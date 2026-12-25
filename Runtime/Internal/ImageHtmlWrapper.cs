using System.Text;

namespace Frogobox.UrlAds.Internal
{
    /// <summary>
    /// Generates a lightweight, zero-script HTML5 wrapper that renders a direct image URL
    /// aspect-fit on a dark <c>#0B0D12</c> backdrop.
    /// </summary>
    public static class ImageHtmlWrapper
    {
        public static string BuildHtml(string imageUrl, string clickUrl, string altText = null)
        {
            string safeImageUrl = EscapeHtmlAttribute(imageUrl ?? string.Empty);
            string safeAlt = EscapeHtmlAttribute(!string.IsNullOrWhiteSpace(altText) ? altText : "Advertisement");
            string imgTag = "<img src=\"" + safeImageUrl + "\" alt=\"" + safeAlt + "\" />";
            string bodyContent = !string.IsNullOrWhiteSpace(clickUrl)
                ? "<a href=\"" + EscapeHtmlAttribute(clickUrl) + "\" aria-label=\"" + safeAlt + "\">" + imgTag + "</a>"
                : imgTag;

            return "<!DOCTYPE html>\n"
                + "<html lang=\"en\">\n"
                + "<head>\n"
                + "  <meta charset=\"utf-8\" />\n"
                + "  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no\" />\n"
                + "  <style>\n"
                + "    html, body {\n"
                + "      margin: 0;\n"
                + "      padding: 0;\n"
                + "      width: 100%;\n"
                + "      height: 100%;\n"
                + "      background-color: #0B0D12;\n"
                + "      overflow: hidden;\n"
                + "    }\n"
                + "    body {\n"
                + "      display: flex;\n"
                + "      align-items: center;\n"
                + "      justify-content: center;\n"
                + "    }\n"
                + "    a {\n"
                + "      display: flex;\n"
                + "      align-items: center;\n"
                + "      justify-content: center;\n"
                + "      width: 100%;\n"
                + "      height: 100%;\n"
                + "      text-decoration: none;\n"
                + "      -webkit-tap-highlight-color: transparent;\n"
                + "    }\n"
                + "    img {\n"
                + "      max-width: 100%;\n"
                + "      max-height: 100%;\n"
                + "      width: auto;\n"
                + "      height: auto;\n"
                + "      object-fit: contain;\n"
                + "      display: block;\n"
                + "      user-select: none;\n"
                + "      -webkit-user-select: none;\n"
                + "    }\n"
                + "  </style>\n"
                + "</head>\n"
                + "<body>" + bodyContent + "</body>\n"
                + "</html>";
        }

        public static string EscapeHtmlAttribute(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            StringBuilder sb = new StringBuilder(value.Length + 16);
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                switch (ch)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\'': sb.Append("&#39;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    default: sb.Append(ch); break;
                }
            }
            return sb.ToString();
        }
    }
}
