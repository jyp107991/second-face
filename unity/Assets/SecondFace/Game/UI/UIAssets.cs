using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace SecondFace.Game.UI
{
    /// <summary>
    /// What the interface needs (BUILD_PLAN §4.2, P5 step 3), built by Second Face/Build UI assets and held by the Boot
    /// scene's <see cref="Bootstrap"/>: the panel settings (the theme, the scale to the screen) and the typefaces as
    /// static SDF font assets (Chakra Petch for all that is read, a stencil for the big names; the theme names them, code that
    /// measures text reads them here).
    /// </summary>
    [CreateAssetMenu(menuName = "Second Face/UI assets")]
    public sealed class UIAssets : ScriptableObject
    {
        public PanelSettings Panel;
        /// <summary>The interface face (Chakra Petch Regular) and its strong cut (SemiBold).</summary>
        public FontAsset Interface, InterfaceStrong;
        /// <summary>What is read at length (Chakra Petch Medium), its italic and its heading cut (Bold).</summary>
        public FontAsset Book, BookItalic, BookHeading;
        /// <summary>The big names alone, the game's and a place's (Big Shoulders Stencil ExtraBold).</summary>
        public FontAsset Display;
        /// <summary>The world map's sheet (MapBake).</summary>
        public Texture2D WorldMap;

        public bool Complete => Panel != null && Panel.themeStyleSheet != null && Interface != null && InterfaceStrong != null
                                && Book != null && BookItalic != null && BookHeading != null && Display != null;
    }
}
