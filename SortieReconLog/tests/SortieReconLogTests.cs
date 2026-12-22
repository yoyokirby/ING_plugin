using Sakuno.KanColle.Amatsukaze.Game.Models;
using Sakuno.KanColle.Amatsukaze.Plugin.SortieReconLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Sakuno.KanColle.Amatsukaze.Game.Models
{
    // The overlay matches these real model types by their full names. The test
    // stand-ins let us exercise the visual-tree code without loading the game
    // models' constructors or their SQLite/API dependencies.
    sealed class SortieInfo
    {
    }

    sealed class MapInfo
    {
    }
}

namespace SortieReconLogTests
{
    static class Program
    {
        static readonly List<string> Failures = new List<string>();

        [STAThread]
        static int Main()
        {
            Run("FindsOnlyTheSortieHeaderTitle", FindsOnlyTheSortieHeaderTitle);
            Run("AddsSummaryInlineToTheTitle", AddsSummaryInlineToTheTitle);
            Run("InjectedSummaryIsNotReusedAsTitle", InjectedSummaryIsNotReusedAsTitle);
            Run("UpdatesOnlyWhenTheContentChanges", UpdatesOnlyWhenTheContentChanges);
            Run("ClearsTheSummaryInline", ClearsTheSummaryInline);

            Console.WriteLine("failures=" + Failures.Count);
            foreach (var failure in Failures)
                Console.WriteLine("FAILURE: " + failure);

            return Failures.Count == 0 ? 0 : 1;
        }

        static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS " + name);
            }
            catch (Exception exception)
            {
                Failures.Add(name + ": " + exception);
                Console.WriteLine("FAIL " + name + ": " + exception.Message);
            }
        }

        static void FindsOnlyTheSortieHeaderTitle()
        {
            var tree = BuildTree();

            var titles = SortieTitleOverlay.FindTitleTextBlocks(tree.Root);

            Assert(titles.Count == 1, "Expected exactly one title, got " + titles.Count);
            Assert(ReferenceEquals(titles[0], tree.Title), "The found title is not the sortie header title.");
            Assert(!titles.Contains(tree.StatusBarMap), "The status-bar map ID must not be treated as the title.");
            Assert(!titles.Contains(tree.UnrelatedTitle), "A title-like map header outside SortieInfo must be ignored.");
        }

        static void AddsSummaryInlineToTheTitle()
        {
            var tree = BuildTree();
            var content = MakeContent("sig-one");

            SortieTitleOverlay.ApplyContent(tree.Root, content);

            var inline = tree.Title.Inlines.OfType<ReconSummaryInline>().SingleOrDefault();
            Assert(inline != null, "Expected one ReconSummaryInline.");
            Assert(inline.Signature == "sig-one", "The summary signature was not stored.");
            Assert(tree.Title.Inlines.OfType<Run>().Count() == 3, "The original runs were modified.");

            // The test process has no ING MaterialIcon type, so material items
            // must fall back to their localized names; the real ING uses icons.
            var panel = inline.Child as StackPanel;
            Assert(panel != null, "Expected a horizontal panel as the inline child.");
            var text = string.Concat(panel.Children.OfType<TextBlock>().Select(t => t.Text));
            Assert(text == "　｜ 航空侦査 铝土×80 / 开发资材×4", "Unexpected fallback text: " + text);

            Assert(!tree.StatusBarMap.Inlines.OfType<ReconSummaryInline>().Any(), "Status-bar text was modified.");
            Assert(!tree.UnrelatedTitle.Inlines.OfType<ReconSummaryInline>().Any(), "Unrelated title was modified.");
            AssertFindTitleCount(tree, 1);
        }

        static void InjectedSummaryIsNotReusedAsTitle()
        {
            var tree = BuildTree();
            var content = MakeContent("sig-one");

            SortieTitleOverlay.ApplyContent(tree.Root, content);
            AssertFindTitleCount(tree, 1);

            // This is the refresh path that used to recurse: every 500ms tick
            // re-applied the same content. The injected label inside the title
            // must never be considered another map title.
            SortieTitleOverlay.ApplyContent(tree.Root, content);
            SortieTitleOverlay.ApplyContent(tree.Root, content);

            AssertFindTitleCount(tree, 1);
            Assert(tree.Title.Inlines.OfType<ReconSummaryInline>().Count() == 1, "The title gained nested summary containers.");
        }

        static void AssertFindTitleCount(MockTree tree, int expected)
        {
            // InlineUIContainer children only become visual children after the
            // TextBlock is measured. Layout is required for this test to model
            // the real ING tree and to catch recursive title recognition.
            tree.Root.Measure(new Size(2000, 2000));
            tree.Root.Arrange(new Rect(0, 0, 2000, 2000));

            var titles = SortieTitleOverlay.FindTitleTextBlocks(tree.Root);
            Assert(titles.Count == expected, "Expected " + expected + " title(s), got " + titles.Count);
            Assert(ReferenceEquals(titles[0], tree.Title), "The finder returned injected summary content as a title.");
        }

        static void UpdatesOnlyWhenTheContentChanges()
        {
            var tree = BuildTree();
            var originalCount = tree.Title.Inlines.Count;
            var first = MakeContent("sig-one");

            SortieTitleOverlay.ApplyContent(tree.Root, first);
            var firstInline = tree.Title.Inlines.OfType<ReconSummaryInline>().Single();
            AssertFindTitleCount(tree, 1);

            SortieTitleOverlay.ApplyContent(tree.Root, first);
            var sameInline = tree.Title.Inlines.OfType<ReconSummaryInline>().Single();
            Assert(ReferenceEquals(firstInline, sameInline), "Identical content should not rebuild the inline.");
            AssertFindTitleCount(tree, 1);

            var second = MakeContent("sig-two");
            second.Groups[0].Items[0].Quantity = 120;
            SortieTitleOverlay.ApplyContent(tree.Root, second);

            var updated = tree.Title.Inlines.OfType<ReconSummaryInline>().ToList();
            Assert(updated.Count == 1, "Summary inline was duplicated.");
            Assert(!ReferenceEquals(updated[0], firstInline), "Changed content should replace the inline.");
            Assert(tree.Title.Inlines.Count == originalCount + 1, "Unexpected extra inlines were added.");
            Assert(updated[0].Signature == "sig-two", "The new summary signature was not stored.");
            AssertFindTitleCount(tree, 1);

            var panel = updated[0].Child as StackPanel;
            var text = string.Concat(panel.Children.OfType<TextBlock>().Select(t => t.Text));
            Assert(text.Contains("铝土×120"), "The changed quantity was not rendered: " + text);
        }

        static void ClearsTheSummaryInline()
        {
            var tree = BuildTree();

            SortieTitleOverlay.ApplyContent(tree.Root, MakeContent("sig-one"));
            SortieTitleOverlay.ClearSummary(tree.Root);

            Assert(!tree.Title.Inlines.OfType<ReconSummaryInline>().Any(), "Summary was not cleared.");
            Assert(tree.Title.Inlines.OfType<Run>().Count() == 3, "The original title runs were lost.");
        }

        static ReconSummaryContent MakeContent(string signature)
        {
            return new ReconSummaryContent
            {
                Label = "　｜ 航空侦査 ",
                Signature = signature,
                Groups = new List<ReconSummaryGroup>
                {
                    new ReconSummaryGroup
                    {
                        Items = new List<ReconSummaryItem>
                        {
                            new ReconSummaryItem { IconKey = "Bauxite", Name = "铝土", Quantity = 80 },
                        },
                    },
                    new ReconSummaryGroup
                    {
                        Items = new List<ReconSummaryItem>
                        {
                            new ReconSummaryItem { IconKey = "DevelopmentMaterial", Name = "开发资材", Quantity = 4 },
                        },
                    },
                },
            };
        }

        static MockTree BuildTree()
        {
            // Only the DataContext types matter here; the values are irrelevant
            // to the visual-tree lookup.
            var sortie = new SortieInfo();
            var map = new MapInfo();

            // The window itself is not a SortieInfo; only the Sortie control's
            // subtree is. This makes the unrelated branch below genuinely
            // outside the sortie view.
            var root = new Grid();
            var sortieBranch = new Grid { DataContext = sortie };

            var sortiePanel = new StackPanel();
            var mapHeader = new StackPanel
            {
                DataContext = map,
                Orientation = Orientation.Horizontal,
            };

            // DataContext is inherited from mapHeader, matching Sortie.xaml.
            var title = new TextBlock();
            title.Inlines.Add(new Run("6-3 ("));
            title.Inlines.Add(new Run("test map"));
            title.Inlines.Add(new Run(")"));

            mapHeader.Children.Add(title);
            mapHeader.Children.Add(new TextBlock { Text = "(gauge)" });
            sortiePanel.Children.Add(mapHeader);
            sortieBranch.Children.Add(sortiePanel);
            root.Children.Add(sortieBranch);

            // Same shape as the status-bar "6-3" text: MapInfo DataContext, but
            // not the first TextBlock of a MapInfo header panel under SortieInfo.
            var statusBar = new StackPanel { DataContext = sortie };
            var statusBarMap = new TextBlock { DataContext = map };
            statusBarMap.Inlines.Add(new Run("6-3"));
            statusBar.Children.Add(statusBarMap);
            sortieBranch.Children.Add(statusBar);

            // A title-like MapInfo header that is not inside a SortieInfo branch.
            var unrelatedHeader = new StackPanel
            {
                DataContext = map,
                Orientation = Orientation.Horizontal,
            };
            var unrelatedTitle = new TextBlock { DataContext = map };
            unrelatedTitle.Inlines.Add(new Run("unrelated"));
            unrelatedHeader.Children.Add(unrelatedTitle);
            root.Children.Add(unrelatedHeader);

            return new MockTree
            {
                Root = root,
                Title = title,
                StatusBarMap = statusBarMap,
                UnrelatedTitle = unrelatedTitle,
            };
        }

        static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message);
        }

        sealed class MockTree
        {
            public Grid Root { get; set; }
            public TextBlock Title { get; set; }
            public TextBlock StatusBarMap { get; set; }
            public TextBlock UnrelatedTitle { get; set; }
        }
    }
}
