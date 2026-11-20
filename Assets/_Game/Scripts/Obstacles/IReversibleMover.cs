using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A wall that travels back and forth along a path and can start from either end of it.
/// The workbench sets Reversed when the wall is placed; the path itself never changes.
/// </summary>
public interface IReversibleMover
{
    /// <summary>When on, the wall starts at the far end of its path and first moves back towards the near end.</summary>
    bool Reversed { get; set; }

    /// <summary>
    /// From the near end of the path to the far end, as it is without Reversed. Zero when the
    /// wall has no path. The workbench uses it to say in words which way the wall moves.
    /// </summary>
    Vector2 TravelDirection { get; }

    /// <summary>
    /// Adds the points of the path to the list, from the near end to the far end. They are in the
    /// space the wall is stored in, so the workbench can draw the route before the wall is placed.
    /// </summary>
    void GetPath(List<Vector2> points);
}
