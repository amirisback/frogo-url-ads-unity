using System.Net;
using System.Net.Sockets;

namespace Frogobox.UrlAds.Engine
{
    /// <summary>
    /// Checks that an ad host resolves via DNS without requesting the marketplace page itself.
    /// </summary>
    public interface IHostResolver
    {
        bool CanResolve(string host);
    }

    public sealed class DnsHostResolver : IHostResolver
    {
        public static readonly DnsHostResolver Instance = new DnsHostResolver();

        private DnsHostResolver() { }

        public bool CanResolve(string host)
        {
            if (string.IsNullOrWhiteSpace(host)) return false;
            try
            {
                IPAddress[] addresses = Dns.GetHostAddresses(host);
                return addresses != null && addresses.Length > 0;
            }
            catch (SocketException)
            {
                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
