using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// Whoever sits across a table (a merchant, a surgeon, a player of Dust): their portrait in its box, or the letter of their name while there is none, and the portrait as soon as there
    /// is. A table asked once, as it opened, and one opened on somebody still being dressed showed the letter to the end (a surgeon's, on a stretch's pictures of 2026-12-27).
    /// </summary>
    public static class FaceBox
    {
        /// <summary>Fills the box. <paramref name="ask"/>: asked again, ten times a second, until it gives a picture (null: what stands there stays).</summary>
        public static void Put(VisualElement box, string name, string letter, Texture face, Func<Texture> ask = null)
        {
            if (face == null && ask != null) face = ask();
            if (face != null) { Picture(box, face); return; }
            var first = DialoguePanel.Initial(name);
            var initial = new Label(string.IsNullOrEmpty(first) ? "?" : first) { name = "initial" };
            initial.AddToClassList(letter);
            box.Add(initial);
            if (ask == null) return;
            var there = false;
            box.schedule.Execute(() =>
            {
                var now = ask();
                if (now == null) return;
                box.Clear();
                Picture(box, now);
                there = true;
            }).Every(100).Until(() => there);
        }

        private static void Picture(VisualElement box, Texture face) =>
            box.Add(new Image { name = "picture", image = face, scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore });
    }
}
