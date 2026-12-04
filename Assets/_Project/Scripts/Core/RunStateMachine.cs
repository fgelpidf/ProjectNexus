using System;

namespace ProjectNexus.Core
{
    public enum GameState
    {
        Boot,
        MainMenu,
        LoadingArena,
        Ready,
        WaveActive,
        Intermission,
        Paused,
        Victory,
        GameOver,
    }

    /// <summary>The legal transitions of a run. Illegal requests are rejected instead of silently applied.</summary>
    public sealed class RunStateMachine
    {
        private GameState _beforePause;

        public RunStateMachine(GameState initial = GameState.LoadingArena) => Current = initial;

        public GameState Current { get; private set; }

        public bool IsPaused => Current == GameState.Paused;
        public bool IsOver => Current == GameState.Victory || Current == GameState.GameOver;

        /// <summary>The state gameplay is in, looking through a pause.</summary>
        public GameState Underlying => IsPaused ? _beforePause : Current;

        public event Action<GameState, GameState> Changed;

        public bool CanTransition(GameState next)
        {
            switch (Current)
            {
                case GameState.Boot: return next == GameState.MainMenu;
                case GameState.MainMenu: return next == GameState.LoadingArena;
                case GameState.LoadingArena: return next == GameState.Ready;
                case GameState.Ready: return next == GameState.WaveActive || next == GameState.Paused || next == GameState.GameOver;
                case GameState.WaveActive:
                    return next == GameState.Intermission || next == GameState.Victory ||
                           next == GameState.GameOver || next == GameState.Paused;
                case GameState.Intermission:
                    return next == GameState.WaveActive || next == GameState.Paused || next == GameState.GameOver;
                case GameState.Paused: return next == _beforePause;
                default: return false;
            }
        }

        public bool TryTransition(GameState next)
        {
            if (!CanTransition(next))
                return false;

            var previous = Current;
            if (next == GameState.Paused)
                _beforePause = previous;
            Current = next;
            Changed?.Invoke(previous, next);
            return true;
        }

        public bool TogglePause() => TryTransition(IsPaused ? _beforePause : GameState.Paused);
    }
}
