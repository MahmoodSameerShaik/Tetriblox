using UnityEngine;
using Tetriblox.Gameplay.Commands;
using Tetriblox.Presentation.Game;

namespace Tetriblox.Presentation.Input
{
    /// <summary>
    /// Captures keyboard/mouse strokes and translates them into simulator commands.
    /// Hooks onto the active GameController in the scene.
    /// </summary>
    public class InputHandler : MonoBehaviour
    {
        private GameController? _gameController;

        private void Start()
        {
            _gameController = FindFirstObjectByType<GameController>();
            if (_gameController == null)
            {
                Debug.LogWarning("[INPUT_HANDLER] GameController not found in active scene. Inputs will be inactive.");
            }
        }

        private void Update()
        {
            if (_gameController == null) return;

            // Horizontal movements
            if (UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow))
            {
                _gameController.DispatchCommand(new MoveLeftCommand());
            }
            else if (UnityEngine.Input.GetKeyDown(KeyCode.RightArrow))
            {
                _gameController.DispatchCommand(new MoveRightCommand());
            }

            // Down drops (Soft Drop)
            if (UnityEngine.Input.GetKey(KeyCode.DownArrow))
            {
                _gameController.DispatchCommand(new SoftDropCommand());
            }

            // Instant drops (Hard Drop)
            if (UnityEngine.Input.GetKeyDown(KeyCode.Space))
            {
                _gameController.DispatchCommand(new HardDropCommand());
            }

            // Rotations
            if (UnityEngine.Input.GetKeyDown(KeyCode.UpArrow) || UnityEngine.Input.GetKeyDown(KeyCode.X))
            {
                _gameController.DispatchCommand(new RotateCommand(1)); // Clockwise
            }
            else if (UnityEngine.Input.GetKeyDown(KeyCode.Z))
            {
                _gameController.DispatchCommand(new RotateCommand(-1)); // Counter-clockwise
            }

            // Hold piece swap
            if (UnityEngine.Input.GetKeyDown(KeyCode.C) || UnityEngine.Input.GetKeyDown(KeyCode.LeftShift))
            {
                _gameController.DispatchCommand(new HoldCommand());
            }
        }
    }
}
