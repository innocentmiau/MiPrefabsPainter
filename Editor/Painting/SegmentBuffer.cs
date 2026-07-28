using System.Collections.Generic;
using UnityEngine;

namespace MiPrefabsPainter.Painting
{
    // Hands Handles.DrawLines an array without allocating one every repaint.
    //
    // DrawLines draws the whole array, so it has to be exactly as long as the segment
    // list, which rules out simply keeping an oversized buffer. It can still be
    // refilled in place whenever the length happens to match, and it usually does:
    // the number of lines barely moves while the cursor slides about at a fixed brush
    // size. Only a real change in how many lines there are allocates.
    //
    // Both things that draw batched lines in the scene view need this, and the scene
    // view repaints far more often than either of them changes.
    public static class SegmentBuffer
    {

        public static Vector3[] Fill(Vector3[] existing, List<Vector3> points)
        {
            Vector3[] target = existing.Length == points.Count ? existing : new Vector3[points.Count];
            points.CopyTo(target);

            return target;
        }
    }
}
