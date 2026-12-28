using System;

namespace Core.Save
{
    public interface ISaveService
    {
        bool HasSave { get; }
        string SaveFilePath { get; }

        event Action OnSaveChanged;

        void Save(GameSaveData data);
        GameSaveData Load();
        bool SaveProgress();
        bool LoadProgress();
        void DeleteSave();
    }
}