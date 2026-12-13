using UnityEngine;

namespace SRMultiplayer
{
    internal static class RussianChatFont
    {
        private static bool fontChecked;
        private static Font chatFont;
        private static GUIStyle baseBox;
        private static GUIStyle baseInput;
        private static GUIStyle chatBox;
        private static GUIStyle chatInput;

        private static Font GetFont()
        {
            if (fontChecked)
                return chatFont;

            fontChecked = true;
            var candidate = Font.CreateDynamicFontFromOSFont(
                new[] { "Arial", "Segoe UI", "Liberation Sans", "DejaVu Sans", "Noto Sans", "Tahoma" },
                14);
            if (candidate == null)
                return null;

            candidate.RequestCharactersInTexture(
                "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя", 14);
            if (!candidate.HasCharacter('Ж') || !candidate.HasCharacter('ё'))
            {
                Object.Destroy(candidate);
                return null;
            }

            candidate.hideFlags = HideFlags.HideAndDontSave;
            chatFont = candidate;
            return chatFont;
        }

        internal static GUIStyle GetBox(GUISkin skin)
        {
            var source = skin.box;
            if (chatBox == null || !ReferenceEquals(baseBox, source))
            {
                baseBox = source;
                chatBox = new GUIStyle(source)
                {
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = true,
                    richText = false,
                    fixedHeight = 0
                };
                var font = GetFont();
                if (font != null)
                    chatBox.font = font;
            }
            return chatBox;
        }

        internal static GUIStyle GetInput(GUISkin skin)
        {
            var source = skin.textArea;
            if (chatInput == null || !ReferenceEquals(baseInput, source))
            {
                baseInput = source;
                chatInput = new GUIStyle(source)
                {
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true,
                    richText = false,
                    fixedHeight = 0
                };
                var font = GetFont();
                if (font != null)
                    chatInput.font = font;
            }
            return chatInput;
        }
    }
}
