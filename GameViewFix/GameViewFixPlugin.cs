using Fiddler;
using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.Diagnostics;

namespace Sakuno.KanColle.Amatsukaze.Plugin.GameViewFix
{
    /// <summary>
    /// ING (legacy branch, generation 1) plugin entry point.
    ///
    /// ING already rewrites the DMM game page with hard-coded CSS in
    /// HeavenlyWind.Game/Proxy/KanColleProxy.cs. Those rules still target the
    /// pre-December-2026 layout. This plugin hooks the same FiddlerCore events
    /// ING uses and injects updated CSS/JS into the game pages before the
    /// browser sees them.
    /// </summary>
    [PluginExport("GameViewFix", "yoyokirby", "1.0.0", "98662528-F0D3-4577-84C0-A13BFBDE65F9")]
    public sealed class GameViewFixPlugin : IPlugin
    {
        static readonly object SubscriptionLock = new object();
        static bool _subscribed;

        public void Initialize()
        {
            lock (SubscriptionLock)
            {
                if (_subscribed)
                    return;

                _subscribed = true;
            }

            FiddlerApplication.BeforeRequest += OnBeforeRequest;
            FiddlerApplication.BeforeResponse += OnBeforeResponse;

            Trace.WriteLine("[GameViewFix] Fiddler hooks installed.");
        }

        static void OnBeforeRequest(Session session)
        {
            try
            {
                if (session != null &&
                    GameViewFixPatcher.ShouldBufferResponse(session.fullUrl))
                {
                    session.bBufferResponse = true;
                }
            }
            catch (Exception exception)
            {
                Trace.WriteLine("[GameViewFix] BeforeRequest failed: " + exception);
            }
        }

        static void OnBeforeResponse(Session session)
        {
            try
            {
                if (session == null)
                    return;

                var url = session.fullUrl;
                if (!GameViewFixPatcher.ShouldBufferResponse(url))
                    return;

                if (session.responseCode < 200 || session.responseCode >= 300)
                    return;

                var contentType = session.oResponse["Content-Type"];
                if (string.IsNullOrEmpty(contentType) ||
                    contentType.IndexOf("html", StringComparison.OrdinalIgnoreCase) < 0)
                    return;

                // ING may already have decoded the body here. Calling this again
                // is harmless and makes the plugin independent of handler order.
                session.utilDecodeResponse();

                var html = session.GetResponseBodyAsString();
                if (string.IsNullOrEmpty(html))
                    return;

                if (html.IndexOf(GameViewFixPatcher.MarkerToken,
                        StringComparison.OrdinalIgnoreCase) >= 0)
                    return;

                var kind = GameViewFixPatcher.Classify(url);
                var injection = GameViewFixPatcher.BuildInjection(kind);
                if (injection.Length == 0)
                    return;

                if (!TryInsertBeforeHeadEnd(session, injection))
                    Trace.WriteLine("[GameViewFix] No </head> found in " + url);
            }
            catch (Exception exception)
            {
                Trace.WriteLine("[GameViewFix] BeforeResponse failed: " + exception);
            }
        }

        static bool TryInsertBeforeHeadEnd(Session session, string injection)
        {
            // utilReplaceInResponse preserves the response's original encoding,
            // which matters for Japanese DMM pages that may not be UTF-8.
            if (session.utilReplaceInResponse("</head>", injection + "</head>"))
                return true;
            if (session.utilReplaceInResponse("</HEAD>", injection + "</HEAD>"))
                return true;
            if (session.utilReplaceInResponse("</Head>", injection + "</Head>"))
                return true;

            return false;
        }
    }
}
