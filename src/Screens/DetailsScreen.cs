using System;
using System.Collections.Generic;
using NineKingsAccess.UI;
using NineKingsAccess.UI.Graph;

namespace NineKingsAccess.Screens
{
    /// <summary>
    /// The details reader Space opens on a focused control: a title and the text below it, one line per
    /// node, so long details can be read line by line, then any links (cards the text mentions): Enter
    /// or Space on a link opens its own page on top, so the nest is followed page by page. A CHILD
    /// screen pushed on the current screen, so Escape returns focus to where it was. Opening jumps
    /// straight to the content (no screen name): the player pressed the key to read it.
    /// </summary>
    public sealed class DetailsScreen : Screen
    {
        /// <summary>A link on a details page: its label and what following it opens.</summary>
        public struct Link
        {
            public string Label;
            public Action Open;
        }

        private readonly string _title;
        private readonly List<string> _lines;
        private readonly List<Link> _links;

        private DetailsScreen(string title, List<string> lines, List<Link> links)
        { _title = title; _lines = lines; _links = links ?? new List<Link>(); }

        /// <summary>Push a details page over the current screen. Says there are no details when it
        /// would be empty. Returns the page, or null when none opened.</summary>
        public static DetailsScreen Open(string title, string text, List<Link> links = null)
        {
            var lines = new List<string>();
            foreach (var raw in (text ?? "").Split('\n'))
            {
                var line = TextUtil.StripRichText(raw)?.Trim();
                if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            if (string.IsNullOrWhiteSpace(title) && lines.Count == 0 && (links == null || links.Count == 0))
            {
                Tts.Speak(Loc.T("nav.no_details"), interrupt: true);
                return null;
            }
            var current = ScreenManager.Current;
            if (current == null) return null;
            var page = new DetailsScreen(title, lines, links);
            current.PushChild(page);
            return page;
        }

        public override string Key => "overlay.details";
        public override bool IsActive() => false; // only ever a child

        public override bool OnBack() { ParentScreen?.RemoveChild(this); return true; }

        public override void Build(GraphBuilder b)
        {
            string k = "details:" + GetHashCode() + ":";
            if (!string.IsNullOrWhiteSpace(_title))
            {
                var title = _title;
                b.AddItem(ControlId.Structural(k + "title"), GraphNodes.Heading(() => title));
            }
            for (int i = 0; i < _lines.Count; i++)
            {
                var line = _lines[i];
                b.AddItem(ControlId.Structural(k + "line:" + i), GraphNodes.Text(() => line));
            }
            for (int i = 0; i < _links.Count; i++)
            {
                var link = _links[i];
                var node = GraphNodes.Button(() => link.Label, link.Open);
                node.OnTooltip = link.Open;
                b.AddItem(ControlId.Structural(k + "link:" + i), node);
            }
        }
    }
}
