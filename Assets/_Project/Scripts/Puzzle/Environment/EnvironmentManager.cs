using System;
using System.Collections.Generic;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using UnityEngine;

namespace Tetriblox.Puzzle.Environment
{
    /// <summary>
    /// Wind environmental modifier: periodically pushes the falling piece horizontally.
    /// </summary>
    public class WindModifier : IBoardModifier
    {
        public string ModifierType => "Wind";
        private float _windTimer;
        private readonly float _windInterval = 2.5f; // Pushes every 2.5 seconds
        private bool _pushRight = true;

        public void OnLevelStart(Gameplay.Board.Board board, GameEngine engine) { _windTimer = 0f; }
        public void OnTurnStart(Gameplay.Board.Board board, GameEngine engine) {}
        public void OnTurnEnd(Gameplay.Board.Board board, GameEngine engine) {}
        public void OnPieceSpawn(Gameplay.Board.Board board, GameEngine engine) {}

        public void Update(Gameplay.Board.Board board, GameEngine engine)
        {
            if (engine.ActivePiece == null || engine.IsGameOver) return;

            _windTimer += Time.deltaTime;
            if (_windTimer >= _windInterval)
            {
                _windTimer = 0f;
                // Alternate direction
                _pushRight = !_pushRight;
                Vector2I pushOffset = new Vector2I(_pushRight ? 1 : -1, 0);

                Vector2I targetPos = engine.ActivePiece.Position + pushOffset;
                // Move piece if it doesn't collide
                if (!board.CheckCollision(engine.ActivePiece.GetShapeBlocks(), targetPos))
                {
                    engine.ActivePiece.Position = targetPos;
                    // Trigger moved event
                    engine.EventBus.Publish(new PieceMovedEvent(targetPos));
                }
            }
        }
    }

    /// <summary>
    /// Gravity Shift modifier: shifts all cells horizontally or rotates board every N turns.
    /// </summary>
    public class GravityShiftModifier : IBoardModifier
    {
        public string ModifierType => "GravityShift";
        private int _turnCounter;
        private readonly int _shiftInterval = 6; // Shifts board left/right every 6 turns

        public void OnLevelStart(Gameplay.Board.Board board, GameEngine engine) { _turnCounter = 0; }
        public void OnTurnStart(Gameplay.Board.Board board, GameEngine engine) {}
        public void OnPieceSpawn(Gameplay.Board.Board board, GameEngine engine) {}

        public void OnTurnEnd(Gameplay.Board.Board board, GameEngine engine)
        {
            _turnCounter++;
            if (_turnCounter >= _shiftInterval)
            {
                _turnCounter = 0;
                ShiftGridHorizontal(board);
            }
        }

        public void Update(Gameplay.Board.Board board, GameEngine engine) {}

        private void ShiftGridHorizontal(Gameplay.Board.Board board)
        {
            int w = board.Configuration.Width;
            int h = board.Configuration.Height;

            // Shift every even row right, odd row left
            for (int y = 0; y < h; y++)
            {
                bool shiftRight = (y % 2 == 0);
                if (shiftRight)
                {
                    CellState last = board.GetCell(new Vector2I(w - 1, y));
                    for (int x = w - 1; x > 0; x--)
                    {
                        board.SetCell(new Vector2I(x, y), board.GetCell(new Vector2I(x - 1, y)));
                    }
                    board.SetCell(new Vector2I(0, y), last);
                }
                else
                {
                    CellState first = board.GetCell(new Vector2I(0, y));
                    for (int x = 0; x < w - 1; x++)
                    {
                        board.SetCell(new Vector2I(x, y), board.GetCell(new Vector2I(x + 1, y)));
                    }
                    board.SetCell(new Vector2I(w - 1, y), first);
                }
            }
        }
    }

    /// <summary>
    /// Fog / Dark Mode modifier: hides cells that are far away from the active piece.
    /// </summary>
    public class FogModifier : IBoardModifier
    {
        public string ModifierType => "Fog";
        public void OnLevelStart(Gameplay.Board.Board board, GameEngine engine) {}
        public void OnTurnStart(Gameplay.Board.Board board, GameEngine engine) {}
        public void OnTurnEnd(Gameplay.Board.Board board, GameEngine engine) {}
        public void Update(Gameplay.Board.Board board, GameEngine engine) {}
        public void OnPieceSpawn(Gameplay.Board.Board board, GameEngine engine) {}
    }

    /// <summary>
    /// Manages active environmental board modifiers per level.
    /// </summary>
    public class EnvironmentManager
    {
        private readonly Gameplay.Board.Board _board;
        private readonly GameEngine _engine;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        
        private readonly List<IBoardModifier> _activeModifiers = new();
        public bool IsFogActive { get; private set; }

        public EnvironmentManager(Gameplay.Board.Board board, GameEngine engine, IEventBus eventBus, ITetribloxLogger logger)
        {
            _board = board;
            _engine = engine;
            _eventBus = eventBus;
            _logger = logger;

            _eventBus.Subscribe<ChangeEnvironmentEvent>(OnChangeEnvironment);
        }

        public void Dispose()
        {
            _eventBus.Unsubscribe<ChangeEnvironmentEvent>(OnChangeEnvironment);
        }

        public void LoadModifiers(List<string> modifiers)
        {
            _activeModifiers.Clear();
            IsFogActive = false;

            if (modifiers == null) return;

            foreach (var modStr in modifiers)
            {
                IBoardModifier? mod = modStr.ToLower() switch
                {
                    "wind" => new WindModifier(),
                    "gravityshift" => new GravityShiftModifier(),
                    "fog" => new FogModifier(),
                    "darkmode" => new FogModifier(), // alias
                    _ => null
                };

                if (mod != null)
                {
                    _activeModifiers.Add(mod);
                    if (mod is FogModifier) IsFogActive = true;
                    mod.OnLevelStart(_board, _engine);
                    _logger.Log(LogSeverity.Info, $"Loaded environmental modifier: {mod.ModifierType}", "ENVIRONMENT");
                }
            }
        }

        public void OnTurnStart()
        {
            foreach (var mod in _activeModifiers) mod.OnTurnStart(_board, _engine);
        }

        public void OnTurnEnd()
        {
            foreach (var mod in _activeModifiers) mod.OnTurnEnd(_board, _engine);
        }

        public void OnPieceSpawn()
        {
            foreach (var mod in _activeModifiers) mod.OnPieceSpawn(_board, _engine);
        }

        public void Update()
        {
            foreach (var mod in _activeModifiers) mod.Update(_board, _engine);
        }

        private void OnChangeEnvironment(ChangeEnvironmentEvent evt)
        {
            if (evt.IsActive)
            {
                // Toggle modifier dynamically during play
                bool exists = _activeModifiers.Exists(m => m.ModifierType.Equals(evt.ModifierType, StringComparison.OrdinalIgnoreCase));
                if (!exists)
                {
                    LoadModifiers(new List<string> { evt.ModifierType });
                }
            }
        }
    }
}
