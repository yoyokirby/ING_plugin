using System;

namespace Sakuno.KanColle.Amatsukaze.Plugin.GameViewFix
{
    /// <summary>
    /// Describes which part of the KanColle web stack an HTML document belongs to.
    /// </summary>
    public enum GamePageKind
    {
        None = 0,
        DmmGamePage,
        DmmGameFrame,
        GameServerPage
    }

    /// <summary>
    /// URL classification and the HTML/CSS/JS that fixes the extracted game view.
    /// This type deliberately has no Fiddler dependency so its logic can be tested
    /// without starting ING or Fiddler.
    /// </summary>
    public static class GameViewFixPatcher
    {
        /// <summary>Text used to detect that this plugin already injected a document.</summary>
        public const string MarkerToken = "ing-gameviewfix";

        public const string StyleId = MarkerToken + "-style";
        public const string ScriptId = MarkerToken + "-script";

        /// <summary>
        /// Classifies a URL. Only the HTML pages that surround or host the game
        /// are matched; every other URL returns <see cref="GamePageKind.None"/>.
        /// </summary>
        public static GamePageKind Classify(string url)
        {
            if (string.IsNullOrEmpty(url))
                return GamePageKind.None;

            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri))
                return GamePageKind.None;

            var host = uri.Host.ToLowerInvariant();
            var path = uri.AbsolutePath;

            // Generation 2 DMM game page (the page ING v1.17 navigates to).
            if (host == "play.games.dmm.com" &&
                path.StartsWith("/game/kancolle", StringComparison.OrdinalIgnoreCase))
                return GamePageKind.DmmGamePage;

            // Previous DMM game page, also accepted for older/newer variants.
            if (host == "pc-play.games.dmm.com" &&
                path.StartsWith("/play/kancolle", StringComparison.OrdinalIgnoreCase))
                return GamePageKind.DmmGamePage;

            if ((host == "www.dmm.com" || host == "www.dmm.co.jp") &&
                path.IndexOf("/netgame/social/-/gadgets/=/app_id=854854", StringComparison.OrdinalIgnoreCase) >= 0)
                return GamePageKind.DmmGamePage;

            // The OpenSocial wrapper that contains the actual game. Since the
            // December 2026 game update this is osapi.games.dmm.com; older
            // clients still use osapi.dmm.com.
            if ((host == "osapi.dmm.com" || host == "osapi.games.dmm.com") &&
                (path.StartsWith("/gadgets/ifr", StringComparison.OrdinalIgnoreCase) ||
                 path.StartsWith("/gadgets/ffr", StringComparison.OrdinalIgnoreCase)))
                return GamePageKind.DmmGameFrame;

            // The HTML shell of the game itself. Assets under /kcs2/ are not
            // matched, otherwise the proxy would buffer every SWF/image.
            if (IsGameServerHost(host) &&
                path.StartsWith("/kcs2/index.php", StringComparison.OrdinalIgnoreCase))
                return GamePageKind.GameServerPage;

            return GamePageKind.None;
        }

        /// <summary>
        /// True when the proxy must buffer this response so that Fiddler can
        /// modify its body. Buffering is requested in BeforeRequest, which is
        /// the only point where it can still be enabled for a response.
        /// </summary>
        public static bool ShouldBufferResponse(string url)
        {
            return Classify(url) != GamePageKind.None;
        }

        /// <summary>
        /// Returns the exact HTML block inserted before &lt;/head&gt;.
        /// </summary>
        public static string BuildInjection(GamePageKind kind)
        {
            if (kind == GamePageKind.None)
                return string.Empty;

            return "<style id=\"" + StyleId + "\">\n" +
                   BuildCss(kind) +
                   "\n</style>\n" +
                   "<script id=\"" + ScriptId + "\">\n" +
                   BuildJavaScript() +
                   "\n</script>\n";
        }

        /// <summary>
        /// Injects the style and the guard script into an HTML document. It is
        /// idempotent and leaves documents without a closing head tag alone.
        /// </summary>
        public static string InjectIntoHtml(string html, string url)
        {
            if (string.IsNullOrEmpty(html))
                return html;

            if (html.IndexOf(MarkerToken, StringComparison.OrdinalIgnoreCase) >= 0)
                return html;

            var kind = Classify(url);
            if (kind == GamePageKind.None)
                return html;

            var headEnd = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            if (headEnd < 0)
                return html;

            return html.Substring(0, headEnd) +
                   BuildInjection(kind) +
                   html.Substring(headEnd);
        }

        static bool IsGameServerHost(string host)
        {
            return host == "kancolle-server.com" ||
                   host.EndsWith(".kancolle-server.com", StringComparison.OrdinalIgnoreCase) ||
                   host == "203.104.209.7" ||
                   host.StartsWith("203.104.209.", StringComparison.OrdinalIgnoreCase);
        }

        static string BuildCss(GamePageKind kind)
        {
            var css = @"
/* GameViewFix: keep the extracted browser view at exactly 1200x720. */
html, body {
    overflow: hidden !important;
    margin: 0 !important;
    padding: 0 !important;
    scrollbar-width: none !important;
}
html::-webkit-scrollbar, body::-webkit-scrollbar {
    display: none !important;
    width: 0 !important;
    height: 0 !important;
}";

            if (kind == GamePageKind.DmmGamePage)
            {
                css += @"

/* DMM game page: hide the site chrome above/below the game. */
#globalNavi, #factory, #ntg-recommend, #dmm-ntgnavi-renew,
#dmm-ntgnavi, .dmm-ntgnavi,
#root header, #root footer, #root aside,
#root > header, #root > footer, #root > aside,
header[class*='_header_'], footer[class*='_footer_'] {
    display: none !important;
}
#root {
    overflow: hidden !important;
}
main[class*='_main_'] {
    width: 1200px !important;
    height: 720px !important;
    min-width: 0 !important;
    min-height: 0 !important;
    max-width: none !important;
    max-height: none !important;
    margin: 0 !important;
    padding: 0 !important;
    overflow: hidden !important;
    justify-content: flex-start !important;
    align-items: flex-start !important;
}
#game_frame {
    position: fixed !important;
    top: 0 !important;
    left: 0 !important;
    width: 1200px !important;
    height: 720px !important;
    max-width: 1200px !important;
    max-height: 720px !important;
    margin: 0 !important;
    padding: 0 !important;
    border: 0 !important;
    overflow: hidden !important;
    z-index: 2147483647 !important;
}";
            }
            else if (kind == GamePageKind.DmmGameFrame)
            {
                css += @"

/* DMM OpenSocial frame: remove the wrapper's spacing and pin the game. */
#spacing_top, #globalNavi, #factory, #ntg-recommend,
#dmm-ntgnavi-renew, #dmm-ntgnavi, .dmm-ntgnavi,
#sectionWrap {
    display: none !important;
}
#contentsWrap {
    width: 1200px !important;
    height: 720px !important;
    max-width: none !important;
    max-height: none !important;
    margin: 0 !important;
    padding: 0 !important;
    overflow: hidden !important;
}
#flashWrap {
    overflow: hidden !important;
}
#htmlWrap, #externalswf, #game_frame {
    position: fixed !important;
    top: 0 !important;
    left: 0 !important;
    width: 1200px !important;
    height: 720px !important;
    max-width: none !important;
    max-height: none !important;
    margin: 0 !important;
    padding: 0 !important;
    border: 0 !important;
    overflow: hidden !important;
    z-index: 2147483647 !important;
}";
            }
            else if (kind == GamePageKind.GameServerPage)
            {
                css += @"

/* kcs2 shell: the game is a full-viewport canvas. */
html, body {
    width: 100% !important;
    height: 100% !important;
}";
            }

            return css;
        }

        static string BuildJavaScript()
        {
            // The page can be a React SPA, so the iframe may not exist yet when
            // this script runs. Lock the ancestors of every iframe/canvas/embed
            // (and of the known DMM game wrappers) for a short while and on
            // every scroll. This is a scoped version of the console snippet
            // from the NGA thread; it does not hide every scrollable element.
            return @"
(function () {
    'use strict';
    var wrapperSelectors = ['#game_frame', '#htmlWrap', '#externalswf'];
    var mediaSelector = 'iframe, canvas, embed, object';

    function lockAncestors(element) {
        var current = element;
        while (current && current.nodeType === 1 && current !== document.documentElement) {
            if (current.style) {
                current.style.setProperty('overflow', 'hidden', 'important');
                current.scrollTop = 0;
                current.scrollLeft = 0;
            }
            current = current.parentElement;
        }
    }

    function apply() {
        var i, j;
        var found;
        var media;
        for (i = 0; i < wrapperSelectors.length; i++) {
            found = document.querySelectorAll(wrapperSelectors[i]);
            for (j = 0; j < found.length; j++)
                lockAncestors(found[j]);
        }
        media = document.querySelectorAll(mediaSelector);
        for (i = 0; i < media.length; i++)
            lockAncestors(media[i]);
        if (window.pageXOffset || window.pageYOffset)
            window.scrollTo(0, 0);
    }

    window.addEventListener('scroll', apply, true);
    window.addEventListener('resize', apply);
    if (document.readyState === 'loading')
        document.addEventListener('DOMContentLoaded', apply);
    apply();

    var ticks = 0;
    var timer = setInterval(function () {
        apply();
        ticks += 1;
        if (ticks >= 30)
            clearInterval(timer);
    }, 500);
})();";
        }
    }
}

