using System;
using System.Collections.Generic;

namespace Core.Save
{
    [Serializable]
    public sealed class GameSaveData
    {
        public int Version = 1;
        public string SavedAtUtc;
        public string CurrentRouteId;
        public int CurrentNodeIndex;
        public List<string> ClearedNodeIds = new List<string>();
        public List<string> SeenDialogueNodes = new List<string>();
    }
}