using SecondFace.Core.Content;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>Whose work is in the game (P12, Core <see cref="Credits"/>): a paper page like the settings, opened from them.</summary>
    public sealed class CreditsScreen : UIScreen
    {
        public ScrollView Page { get; private set; }

        protected internal override VisualElement Build()
        {
            var root = new VisualElement();
            root.AddToClassList("sf-creation");
            root.AddToClassList("sf-menu");
            var safe = new VisualElement();
            safe.AddToClassList(UIService.SafeClass);
            root.Add(safe);
            var body = new VisualElement();
            body.AddToClassList("sf-menu__body");
            safe.Add(body);
            var paper = new VisualElement();
            paper.AddToClassList("sf-creation__paper");
            body.Add(paper);
            paper.Add(SettingsScreen.Head(Strings.Get("credits.title"), Close));
            Page = new ScrollView(ScrollViewMode.Vertical)
            {
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
            };
            Page.AddToClassList("sf-creation__scroll");
            paper.Add(Page);
            foreach (var s in Credits.All)
            {
                Text(Strings.Get("credits." + s.Key).ToUpperInvariant(), "sf-creation__heading");
                foreach (var l in s.Lines)
                {
                    Text(l.Who, "sf-credits__who");
                    Text(l.What, "sf-credits__what");
                    Text(l.Terms, "sf-credits__terms");
                }
            }
            Text(Strings.Get("credits.thanks"), "sf-credits__thanks");
            Text(Credits.Mit, "sf-credits__terms");
            return root;
        }

        private void Text(string text, string cls)
        {
            var l = new Label(text);
            l.AddToClassList(cls);
            Page.Add(l);
        }
    }
}
