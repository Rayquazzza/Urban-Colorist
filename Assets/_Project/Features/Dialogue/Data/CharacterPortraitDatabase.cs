using System;
using System.Collections.Generic;
using UnityEngine;

namespace Features.Dialogue
{
    [CreateAssetMenu(menuName = "Urban Colorist/Dialogue/Portrait Database", fileName = "CharacterPortraitDatabase")]
    public sealed class CharacterPortraitDatabase : ScriptableObject
    {
        [Serializable]
        public sealed class ExpressionSprite
        {
            public string ExpressionId = "default";
            public Sprite Sprite;
        }

        [Serializable]
        public sealed class CharacterEntry
        {
            public string CharacterName;
            public Color AccentColor = new Color(0.9f, 0.18f, 0.3f, 1f);
            public Sprite DefaultPortrait;
            public List<ExpressionSprite> Expressions = new List<ExpressionSprite>();
        }

        [SerializeField] private List<CharacterEntry> _characters = new List<CharacterEntry>();

        public bool TryGetCharacter(string characterName, out CharacterEntry entry)
        {
            string key = characterName != null ? characterName.Trim() : string.Empty;
            for (int i = 0; i < _characters.Count; i++)
            {
                CharacterEntry candidate = _characters[i];
                if (candidate == null || string.IsNullOrWhiteSpace(candidate.CharacterName))
                    continue;

                if (string.Equals(candidate.CharacterName.Trim(), key, StringComparison.OrdinalIgnoreCase))
                {
                    entry = candidate;
                    return true;
                }
            }

            entry = null;
            return false;
        }

        public Sprite GetPortrait(string characterName, string expression = "default")
        {
            if (!TryGetCharacter(characterName, out CharacterEntry entry))
                return null;

            if (!string.IsNullOrWhiteSpace(expression)
                && !string.Equals(expression, "default", StringComparison.OrdinalIgnoreCase))
            {
                for (int i = 0; i < entry.Expressions.Count; i++)
                {
                    ExpressionSprite exp = entry.Expressions[i];
                    if (exp != null && string.Equals(exp.ExpressionId, expression, StringComparison.OrdinalIgnoreCase))
                        return exp.Sprite != null ? exp.Sprite : entry.DefaultPortrait;
                }
            }

            return entry.DefaultPortrait;
        }
    }
}