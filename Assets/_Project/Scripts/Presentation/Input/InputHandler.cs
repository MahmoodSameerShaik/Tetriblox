using UnityEngine;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Commands;
using Tetriblox.Infrastructure.Logging;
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
        private RectTransform? _boardFrameRt;
        private ITetribloxLogger? _logger;

        // Gesture tracking variables
        private bool _isDraggingOnBoard = false;
        private bool _hasDragged = false;
        private Vector2 _dragStartPos;
        private Vector2 _lastMovePos;
        private float _dragAccumulatedX = 0f;
        private float _lastTapTime = 0f;
        private float _softDropTimer = 0f;

        private void Start()
        {
            _logger = FindFirstObjectByType<Bootstrapper>()?.Container.Resolve<ITetribloxLogger>();
            _gameController = FindFirstObjectByType<GameController>();
            if (_gameController == null)
            {
                _logger?.Log(LogSeverity.Warning, "GameController not found in active scene. Inputs will be inactive.", "INPUT_HANDLER");
            }
        }

        private void Update()
        {
            if (_gameController == null) return;

            EnsureBoardFrame();
            HandleKeyboardInput();
            HandleGestureInput();
        }

        private void EnsureBoardFrame()
        {
            if (_boardFrameRt == null)
            {
                GameObject boardFrameObj = GameObject.Find("BoardFrame");
                if (boardFrameObj != null)
                {
                    _boardFrameRt = boardFrameObj.GetComponent<RectTransform>();
                }
            }
        }

        private void HandleKeyboardInput()
        {
            if (_gameController == null || _gameController.IsTargetModeActive) return;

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

        private void HandleGestureInput()
        {
            if (_gameController == null || _boardFrameRt == null) return;

            Vector2 touchPos = Vector2.zero;
            bool touchBegan = false;
            bool touchHeld = false;
            bool touchEnded = false;

            if (UnityEngine.Input.touchCount > 0)
            {
                // Multi-touch: ignore additional fingers, only first touch is processed
                Touch touch = UnityEngine.Input.GetTouch(0);
                touchPos = touch.position;
                touchBegan = touch.phase == TouchPhase.Began;
                touchHeld = touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary;
                touchEnded = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
            }
            else if (UnityEngine.Input.GetMouseButton(0) || UnityEngine.Input.GetMouseButtonDown(0) || UnityEngine.Input.GetMouseButtonUp(0))
            {
                touchPos = UnityEngine.Input.mousePosition;
                touchBegan = UnityEngine.Input.GetMouseButtonDown(0);
                touchHeld = UnityEngine.Input.GetMouseButton(0) && !touchBegan;
                touchEnded = UnityEngine.Input.GetMouseButtonUp(0);
            }
            else
            {
                return;
            }

            if (touchBegan)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(_boardFrameRt, touchPos, Camera.main))
                {
                    _isDraggingOnBoard = true;
                    _hasDragged = false;
                    _dragStartPos = touchPos;
                    _lastMovePos = touchPos;
                    _dragAccumulatedX = 0f;
                }
            }
            else if (touchHeld && _isDraggingOnBoard)
            {
                if (_gameController.IsTargetModeActive) return; // Block dragging in target mode

                float distFromStart = Vector2.Distance(touchPos, _dragStartPos);
                if (distFromStart > 20f)
                {
                    _hasDragged = true;
                }

                // 1. Horizontal drag movement (Left / Right)
                float deltaX = touchPos.x - _lastMovePos.x;
                _dragAccumulatedX += deltaX;
                _lastMovePos = touchPos;

                float horizontalThreshold = Screen.width * 0.08f;
                if (_dragAccumulatedX > horizontalThreshold)
                {
                    _gameController.DispatchCommand(new MoveRightCommand());
                    _dragAccumulatedX = 0f;
                }
                else if (_dragAccumulatedX < -horizontalThreshold)
                {
                    _gameController.DispatchCommand(new MoveLeftCommand());
                    _dragAccumulatedX = 0f;
                }

                // 2. Downward drag movement (Soft Drop speed control)
                float deltaY = _dragStartPos.y - touchPos.y; // downward is positive
                float verticalThreshold = Screen.height * 0.05f;
                if (deltaY > verticalThreshold)
                {
                    float dragDepth = deltaY - verticalThreshold;
                    float maxDrag = Screen.height * 0.25f;
                    float pct = Mathf.Clamp01(dragDepth / maxDrag);
                    
                    _softDropTimer += Time.deltaTime;
                    float interval = Mathf.Lerp(0.24f, 0.035f, pct);
                    if (_softDropTimer >= interval)
                    {
                        _gameController.DispatchCommand(new SoftDropCommand());
                        _softDropTimer = 0f;
                    }
                }
                else
                {
                    _softDropTimer = 0f;
                }
            }
            else if (touchEnded)
            {
                if (_isDraggingOnBoard)
                {
                    if (!_hasDragged)
                    {
                        if (_gameController.IsTargetModeActive)
                        {
                            Vector2 localPos;
                            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                                _boardFrameRt,
                                touchPos,
                                Camera.main,
                                out localPos
                            );
                            
                            float cellWidth = _boardFrameRt.rect.width / 10f;
                            float cellHeight = _boardFrameRt.rect.height / 20f;
                            
                            float normalizedX = localPos.x + (_boardFrameRt.rect.width / 2f);
                            float normalizedY = localPos.y + (_boardFrameRt.rect.height / 2f);
                            
                            int col = Mathf.FloorToInt(normalizedX / cellWidth);
                            int row = Mathf.FloorToInt(normalizedY / cellHeight);
                            
                            col = Mathf.Clamp(col, 0, 9);
                            row = Mathf.Clamp(row, 0, 19);
                            
                            _gameController.SubmitTargetCell(new Vector2I(col, row));
                        }
                        else
                        {
                            float timeSinceLastTap = Time.time - _lastTapTime;
                            if (timeSinceLastTap < 0.3f)
                            {
                                _gameController.DispatchCommand(new HardDropCommand());
                                _lastTapTime = 0f;
                            }
                            else
                            {
                                _gameController.DispatchCommand(new RotateCommand(1));
                                _lastTapTime = Time.time;
                            }
                        }
                    }
                }
                _isDraggingOnBoard = false;
                _hasDragged = false;
            }
        }
    }
}
