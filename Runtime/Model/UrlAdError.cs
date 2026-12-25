using System;

namespace Frogobox.UrlAds.Model
{
    /// <summary>
    /// Describes a non-fatal error returned via SDK load or show callbacks.
    /// </summary>
    public sealed class UrlAdError
    {
        public UrlAdErrorCode Code { get; private set; }
        public string Message { get; private set; }
        public Exception Cause { get; private set; }

        public UrlAdError(UrlAdErrorCode code, string message, Exception cause = null)
        {
            Code = code;
            Message = message ?? string.Empty;
            Cause = cause;
        }

        public override string ToString()
        {
            return "UrlAdError(Code=" + Code + ", Message='" + Message + "')";
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj)) return true;
            UrlAdError other = obj as UrlAdError;
            if (other == null) return false;
            return Code == other.Code
                && string.Equals(Message, other.Message, StringComparison.Ordinal)
                && Equals(Cause, other.Cause);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)Code;
                hash = (hash * 31) + (Message != null ? Message.GetHashCode() : 0);
                hash = (hash * 31) + (Cause != null ? Cause.GetHashCode() : 0);
                return hash;
            }
        }
    }
}
