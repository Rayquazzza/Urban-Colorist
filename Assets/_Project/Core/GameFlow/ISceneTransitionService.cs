namespace Core.GameFlow
{
    public interface ISceneTransitionService
    {
        bool IsTransitioning { get; }
        SceneTransitionMode DefaultMode { get; set; }
        void LoadScene(string sceneName, SceneTransitionMode mode = SceneTransitionMode.Default);
    }
}