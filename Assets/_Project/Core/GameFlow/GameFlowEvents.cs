namespace Core.GameFlow
{
    public struct StartRunRequestedEvent
    {
        public string RouteId;
        public SceneTransitionMode TransitionMode;
    }

    public struct ReturnToTitleRequestedEvent
    {
        public SceneTransitionMode TransitionMode;
    }

    public struct MapNodeSelectedEvent
    {
        public int NodeIndex;
        public string NodeId;
        public string EncounterId;
        public SceneTransitionMode TransitionMode;
    }

    public struct BattleFinishedEvent
    {
        public bool PlayerWon;
        public SceneTransitionMode TransitionMode;
        public bool OverrideDefeatBehavior;
        public bool ReturnToTitleOnDefeat;
    }

    public struct SceneTransitionRequestedEvent
    {
        public string SceneName;
        public SceneTransitionMode TransitionMode;
    }

    public struct ContinueRunRequestedEvent
    {
        public string FallbackRouteId;
        public SceneTransitionMode TransitionMode;
    }
}