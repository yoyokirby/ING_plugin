using Fiddler;
using Sakuno.KanColle.Amatsukaze.Extensibility;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace GameViewFixTests
{
    /// <summary>
    /// Tests the plugin outside ING. It verifies URL matching, HTML injection,
    /// real FiddlerCore Session modification, MEF export discovery and plugin
    /// initialization. It does NOT start ING or contact DMM.
    /// </summary>
    internal class Program
    {
        static int _failures;

        [ImportMany]
        public IEnumerable<Lazy<IPlugin, IPluginMetadata>> Plugins { get; set; }

        static void Check(string name, bool condition, string detail = "")
        {
            Console.WriteLine((condition ? "PASS " : "FAIL ") + name +
                              (string.IsNullOrEmpty(detail) ? "" : " :: " + detail));
            if (!condition)
                _failures++;
        }

        static Session MakeSession(string host, string path, string contentType, string body, int responseCode)
        {
            var request = "GET " + path + " HTTP/1.1\r\nHost: " + host +
                          "\r\nConnection: close\r\n\r\n";
            var responseBody = Encoding.UTF8.GetBytes(body);
            var response = "HTTP/1.1 " + responseCode + " X\r\nContent-Type: " + contentType +
                           "\r\nContent-Length: " + responseBody.Length +
                           "\r\nConnection: close\r\n\r\n" + body;
            return new Session(Encoding.ASCII.GetBytes(request), Encoding.UTF8.GetBytes(response));
        }

        static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.Error.WriteLine("Usage: GameViewFixTests.exe <path to HeavenlyWind.Plugin.GameViewFix.dll>");
                return 3;
            }

            try
            {
                var assembly = Assembly.Load(File.ReadAllBytes(args[0]));
                var pluginType = assembly.GetType(
                    "Sakuno.KanColle.Amatsukaze.Plugin.GameViewFix.GameViewFixPlugin");
                var patcherType = assembly.GetType(
                    "Sakuno.KanColle.Amatsukaze.Plugin.GameViewFix.GameViewFixPatcher");

                Check("plugin entry point exists", pluginType != null, "");
                Check("patcher type exists", patcherType != null, "");
                if (pluginType == null || patcherType == null)
                    return Finish();

                var classify = patcherType.GetMethod("Classify");
                var inject = patcherType.GetMethod("InjectIntoHtml");
                var buildInjection = patcherType.GetMethod("BuildInjection");

                var html = "<!doctype html><html><head><title>x</title></head><body>game</body></html>";

                Check("classify play page",
                    classify.Invoke(null, new object[] { "https://play.games.dmm.com/game/kancolle" }).ToString() == "DmmGamePage");
                Check("classify new osapi",
                    classify.Invoke(null, new object[] { "https://osapi.games.dmm.com/gadgets/ifr?aid=854854" }).ToString() == "DmmGameFrame");
                Check("classify old osapi",
                    classify.Invoke(null, new object[] { "https://osapi.dmm.com/gadgets/ifr?aid=854854" }).ToString() == "DmmGameFrame");
                Check("classify kcs2",
                    classify.Invoke(null, new object[] { "https://kancolle-server.com/kcs2/index.php?api_root=/kcsapi" }).ToString() == "GameServerPage");
                Check("ignore kcs2 asset",
                    classify.Invoke(null, new object[] { "https://kancolle-server.com/kcs2/resources/foo.swf" }).ToString() == "None");
                Check("ignore unrelated site",
                    classify.Invoke(null, new object[] { "https://bbs.nga.cn/read.php?tid=48133690" }).ToString() == "None");

                var patched = (string)inject.Invoke(null,
                    new object[] { html, "https://play.games.dmm.com/game/kancolle" });
                Check("style inserted before head end",
                    patched.Contains("id=\"ing-gameviewfix-style\"") &&
                    patched.IndexOf("id=\"ing-gameviewfix-style\"") < patched.IndexOf("</head>"));
                Check("guard script inserted", patched.Contains("id=\"ing-gameviewfix-script\""));
                Check("page-level CSS pins game frame", patched.Contains("position: fixed !important"));
                Check("idempotent",
                    (string)inject.Invoke(null,
                        new object[] { patched, "https://play.games.dmm.com/game/kancolle" }) == patched);
                Check("uppercase HEAD is handled",
                    ((string)inject.Invoke(null,
                        new object[] { "<html><HEAD></HEAD><BODY>x</BODY></html>", "https://play.games.dmm.com/game/kancolle" }))
                        .Contains("ing-gameviewfix-style"));

                var kindType = assembly.GetType(
                    "Sakuno.KanColle.Amatsukaze.Plugin.GameViewFix.GamePageKind");
                var frameInjection = buildInjection.Invoke(null,
                    new object[] { Enum.Parse(kindType, "DmmGameFrame") });
                Check("osapi CSS has #htmlWrap",
                    frameInjection != null && frameInjection.ToString().Contains("#htmlWrap"));

                var onBeforeRequest = pluginType.GetMethod("OnBeforeRequest",
                    BindingFlags.NonPublic | BindingFlags.Static);
                var onBeforeResponse = pluginType.GetMethod("OnBeforeResponse",
                    BindingFlags.NonPublic | BindingFlags.Static);

                var session = MakeSession("play.games.dmm.com", "/game/kancolle",
                    "text/html; charset=utf-8", html, 200);
                Check("session fullUrl", session.fullUrl == "http://play.games.dmm.com/game/kancolle", session.fullUrl);
                onBeforeRequest.Invoke(null, new object[] { session });
                Check("response requested to be buffered", session.bBufferResponse);
                onBeforeResponse.Invoke(null, new object[] { session });
                Check("real Session response modified",
                    session.GetResponseBodyAsString().Contains("ing-gameviewfix-style"));

                var newOsapi = MakeSession("osapi.games.dmm.com", "/gadgets/ifr?aid=854854",
                    "text/html; charset=UTF-8", html, 200);
                onBeforeRequest.Invoke(null, new object[] { newOsapi });
                onBeforeResponse.Invoke(null, new object[] { newOsapi });
                var osapiHtml = newOsapi.GetResponseBodyAsString();
                Check("new osapi host modified", osapiHtml.Contains("ing-gameviewfix-style"));
                Check("new osapi CSS has #htmlWrap", osapiHtml.Contains("#htmlWrap"));

                var jsonSession = MakeSession("play.games.dmm.com", "/game/kancolle",
                    "application/json", "{\"a\":1}", 200);
                onBeforeRequest.Invoke(null, new object[] { jsonSession });
                onBeforeResponse.Invoke(null, new object[] { jsonSession });
                Check("non-HTML untouched", jsonSession.GetResponseBodyAsString() == "{\"a\":1}");

                var errorSession = MakeSession("play.games.dmm.com", "/game/kancolle",
                    "text/html", html, 400);
                onBeforeResponse.Invoke(null, new object[] { errorSession });
                Check("error page untouched", !errorSession.GetResponseBodyAsString().Contains("ing-gameviewfix-style"));

                Check("MEF export + Initialize() succeeds", installMefTest(assembly));

                return Finish();
            }
            catch (Exception exception)
            {
                Console.WriteLine("EXCEPTION: " + exception);
                return 2;
            }
        }

        static bool installMefTest(Assembly assembly)
        {
            try
            {
                var catalog = new AssemblyCatalog(assembly);
                using (var container = new CompositionContainer(catalog))
                {
                    var host = new Program();
                    container.ComposeParts(host);
                    foreach (var plugin in host.Plugins)
                    {
                        var metadata = plugin.Metadata;
                        Console.WriteLine("  plugin=" + metadata.Name + "|" + metadata.Author + "|" +
                                          metadata.Version + "|" + metadata.Guid);
                        plugin.Value.Initialize();
                    }
                    return host.Plugins.Any(p => p.Metadata.Name == "GameViewFix");
                }
            }
            catch (Exception exception)
            {
                Console.WriteLine("MEF/Initialize exception: " + exception);
                return false;
            }
        }

        static int Finish()
        {
            Console.WriteLine("failures=" + _failures);
            return _failures == 0 ? 0 : 1;
        }
    }
}
