using System.Net.Http;

namespace JCA.Mobile.Services
{
    /// <summary>
    /// The one place that decides which Jaguar-Tools server the app talks to.
    /// Release builds always use production. Debug builds use production too, unless
    /// <see cref="UseLocalServer"/> is switched on to test against the dev server on your PC.
    /// </summary>
    public static class ApiConfig
    {
        public const string ProductionUrl = "https://tools.jcadm.org";

#if DEBUG
        /// <summary>
        /// Set to true to point a Debug build at the local Jaguar-Tools dev server.
        /// Google sign-in on the local server must allow the matching redirect URL.
        /// </summary>
        public static readonly bool UseLocalServer = false;

        /// <summary>
        /// Local dev server. The Android emulator reaches the host PC at 10.0.2.2; a physical
        /// phone or the iOS simulator on the Mac needs the PC's LAN address or a dev tunnel URL.
        /// </summary>
        public static readonly string LocalUrl = DeviceInfo.Platform == DevicePlatform.Android
            ? "https://10.0.2.2:58563"
            : "https://localhost:58563";

        public static string BaseUrl => UseLocalServer ? LocalUrl : ProductionUrl;
#else
        public static readonly bool UseLocalServer = false;

        public static string BaseUrl => ProductionUrl;
#endif

        /// <summary>Turns a server-relative path such as /uploads/maintenance/x.jpg into a full URL.</summary>
        public static string ToAbsoluteUrl(string path) => $"{BaseUrl}{path}";

        /// <summary>
        /// The innermost HTTP handler for every service. Only a Debug build pointed at the local
        /// server skips certificate validation (for the self-signed dev certificate).
        /// </summary>
        public static HttpMessageHandler CreateInnerHandler()
        {
            HttpClientHandler handler = new HttpClientHandler();
#if DEBUG
            if (UseLocalServer)
            {
                handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
            }
#endif
            return handler;
        }
    }
}
