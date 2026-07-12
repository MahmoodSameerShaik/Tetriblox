using System;
using System.Collections.Generic;
using UnityEngine;
using Tetriblox.Puzzle.Levels;

namespace Tetriblox.LevelValidation.Validation
{
    /// <summary>
    /// Interface for structural level schema validators.
    /// </summary>
    public interface ILevelValidator
    {
        /// <summary>
        /// Validates the JSON content of a level, outputting error messages if unsolvable.
        /// </summary>
        bool ValidateLevel(string levelJson, out string errorMessage);
    }

    /// <summary>
    /// Evaluates structural level schema configurations to prevent unsolvable stage layouts.
    /// </summary>
    public class LevelValidator : ILevelValidator
    {
        /// <inheritdoc />
        public bool ValidateLevel(string levelJson, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (string.IsNullOrEmpty(levelJson))
            {
                errorMessage = "JSON content is empty.";
                return false;
            }

            try
            {
                LevelDefinition level = JsonUtility.FromJson<LevelDefinition>(levelJson);
                if (level == null || string.IsNullOrEmpty(level.Id))
                {
                    errorMessage = "Level has invalid metadata structure or missing ID.";
                    return false;
                }

                // 1. Board Size Validation
                var config = level.BoardConfig;
                if (config.Width < 4 || config.Width > 20)
                {
                    errorMessage = $"Invalid board width: {config.Width}. Width must be between 4 and 20.";
                    return false;
                }
                if (config.Height < 4 || config.Height > 30)
                {
                    errorMessage = $"Invalid board height: {config.Height}. Height must be between 4 and 30.";
                    return false;
                }
                if (config.HiddenRows < 2)
                {
                    errorMessage = $"Too few hidden rows: {config.HiddenRows}. Must be at least 2.";
                    return false;
                }

                // 2. Spawn Position Validation
                if (config.SpawnPosition.X < 0 || config.SpawnPosition.X >= config.Width ||
                    config.SpawnPosition.Y < config.Height || config.SpawnPosition.Y >= config.Height + config.HiddenRows)
                {
                    errorMessage = $"Invalid spawn position: ({config.SpawnPosition.X}, {config.SpawnPosition.Y}). Must spawn inside hidden rows.";
                    return false;
                }

                // 3. Spawn Obstruction Check
                foreach (var block in level.InitialBoard)
                {
                    if (block.X == config.SpawnPosition.X && block.Y == config.SpawnPosition.Y)
                    {
                        errorMessage = "Spawn position is obstructed by an initial block placement.";
                        return false;
                    }
                }

                // 4. Star and Score Validation
                if (level.Metadata.Star3Threshold < level.Metadata.Star2Threshold ||
                    level.Metadata.Star2Threshold < level.Metadata.Star1Threshold)
                {
                    errorMessage = "Star reward thresholds are configured out of order.";
                    return false;
                }

                // 5. Piece Sequence Validation
                if (level.PieceSequence == null || level.PieceSequence.Count == 0)
                {
                    // No sequence defined: defaults to endless randomizer bag, which is valid
                }
                else
                {
                    foreach (string piece in level.PieceSequence)
                    {
                        string clean = piece.Trim().ToUpper();
                        if (clean != "I" && clean != "O" && clean != "T" && clean != "S" && clean != "Z" && clean != "J" && clean != "L")
                        {
                            errorMessage = $"Piece sequence contains invalid piece type: '{piece}'.";
                            return false;
                        }
                    }
                }

                // 6. Solvability & Objective Reachability
                int starBlockCountOnBoard = 0;
                int iceBlockCountOnBoard = 0;
                int lockedBlockCountOnBoard = 0;
                int steelBlockCountOnBoard = 0;

                foreach (var b in level.InitialBoard)
                {
                    if (b.X < 0 || b.X >= config.Width || b.Y < 0 || b.Y >= config.Height)
                    {
                        errorMessage = $"Initial block coordinate out of board bounds: ({b.X}, {b.Y}).";
                        return false;
                    }

                    if (b.Type == "StarBlock") starBlockCountOnBoard++;
                    else if (b.Type == "IceBlock") iceBlockCountOnBoard++;
                    else if (b.Type == "LockedBlock") lockedBlockCountOnBoard++;
                    else if (b.Type == "SteelBlock") steelBlockCountOnBoard++;
                }

                foreach (var obj in level.Objectives)
                {
                    if (obj.TargetValue <= 0)
                    {
                        errorMessage = $"Objective {obj.Type} has invalid target value: {obj.TargetValue}.";
                        return false;
                    }

                    if (obj.Type == "CollectStars")
                    {
                        if (obj.TargetValue > starBlockCountOnBoard)
                        {
                            errorMessage = $"Star collection target ({obj.TargetValue}) exceeds total StarBlocks placed on board ({starBlockCountOnBoard}). Unsolvable layout.";
                            return false;
                        }
                    }
                    else if (obj.Type == "DestroyObstacle")
                    {
                        if (obj.TargetItem == "IceBlock" && obj.TargetValue > iceBlockCountOnBoard)
                        {
                            errorMessage = $"Ice destruction target ({obj.TargetValue}) exceeds total IceBlocks placed on board ({iceBlockCountOnBoard}).";
                            return false;
                        }
                        if (obj.TargetItem == "LockedBlock" && obj.TargetValue > lockedBlockCountOnBoard)
                        {
                            errorMessage = $"Locked block target ({obj.TargetValue}) exceeds total LockedBlocks placed on board ({lockedBlockCountOnBoard}).";
                            return false;
                        }
                        if (obj.TargetItem == "SteelBlock")
                        {
                            errorMessage = "Steel block objectives are invalid because steel blocks are indestructible. Unsolvable layout.";
                            return false;
                        }
                    }
                    else if (obj.Type == "ClearLines")
                    {
                        if (level.PieceSequence != null && level.PieceSequence.Count > 0)
                        {
                            int maxPossibleLines = (level.PieceSequence.Count * 4) / config.Width;
                            if (obj.TargetValue > maxPossibleLines + 2)
                            {
                                errorMessage = $"Line clear target ({obj.TargetValue}) is unreachable with piece sequence length of {level.PieceSequence.Count}.";
                                return false;
                            }
                        }

                        // Every tetromino fills at most 4 cells, and each row needs config.Width
                        // cells filled to clear - so clearing N rows needs at least
                        // ceil(N * Width / 4) placements no matter how efficiently they stack
                        // (even with perfect multi-row Tetris clears). A finite PlacementLimit
                        // below that floor makes the objective mathematically impossible.
                        if (level.PlacementLimit > 0)
                        {
                            int minPossiblePlacements = (obj.TargetValue * config.Width + 3) / 4;
                            if (level.PlacementLimit < minPossiblePlacements)
                            {
                                errorMessage = $"Line clear target ({obj.TargetValue}) needs at least {minPossiblePlacements} placements on a {config.Width}-wide board, but PlacementLimit is only {level.PlacementLimit}. Unsolvable layout.";
                                return false;
                            }
                        }
                    }
                }

                // 7. Portal pair validation - every PortalTile Group must appear on exactly 2 cells
                var portalGroupCounts = new Dictionary<string, int>();
                foreach (var b in level.InitialBoard)
                {
                    if (b.Type == "PortalTile" && !string.IsNullOrEmpty(b.Group))
                    {
                        portalGroupCounts.TryGetValue(b.Group, out int count);
                        portalGroupCounts[b.Group] = count + 1;
                    }
                }
                foreach (var kvp in portalGroupCounts)
                {
                    if (kvp.Value != 2)
                    {
                        errorMessage = $"Portal group '{kvp.Key}' has {kvp.Value} PortalTile(s) - exactly 2 are required for a valid teleport pair.";
                        return false;
                    }
                }

                // 8. Dangling trigger validation - SwitchActivated triggers must reference a real switch
                if (level.Triggers != null)
                {
                    foreach (var trigger in level.Triggers)
                    {
                        if (trigger.ConditionType == "SwitchActivated")
                        {
                            bool hasMatchingSwitch = level.InitialBoard.Exists(b =>
                                b.Type == "SwitchTile" && b.X == trigger.SwitchX && b.Y == trigger.SwitchY);
                            if (!hasMatchingSwitch)
                            {
                                errorMessage = $"Trigger condition 'SwitchActivated' at ({trigger.SwitchX}, {trigger.SwitchY}) has no matching SwitchTile in InitialBoard.";
                                return false;
                            }
                        }
                    }
                }

                // 9. Boss config sanity - if a boss type is specified, it must have positive HP
                if (level.Boss != null && !string.IsNullOrEmpty(level.Boss.BossType) && level.Boss.MaxHp <= 0)
                {
                    errorMessage = $"Boss '{level.Boss.BossType}' has non-positive MaxHp ({level.Boss.MaxHp}).";
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                errorMessage = $"Exception encountered parsing level: {ex.Message}";
                return false;
            }
        }
    }
}
