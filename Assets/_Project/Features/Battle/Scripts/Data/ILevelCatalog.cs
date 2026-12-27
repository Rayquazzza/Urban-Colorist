using System.Collections.Generic;
namespace Features.Battle
{
    public interface ILevelCatalog
    {
        IReadOnlyList<LevelData> Levels { get; }
        bool TryGetLevel(string encounterId, out LevelData level);
    }
}

