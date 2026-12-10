namespace Gasoline.Core
{
    /// <summary>Fases do fluxo de corrida. Ids usados pela StateMachine do RaceDirector.</summary>
    public static class RacePhase
    {
        public const string Loading = "Loading";
        public const string Intro = "Intro";
        public const string Countdown = "Countdown";
        public const string Racing = "Racing";
        public const string Finished = "Finished";
        public const string Results = "Results";
    }

    public enum ParticipantKind
    {
        LocalPlayer = 0,
        AI = 1,
        RemotePlayer = 2
    }

    public enum AIDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
        Insane = 3
    }
}
