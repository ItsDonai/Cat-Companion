using System;
using System.Collections.Generic;
using System.Drawing;

// Frame is the full window. Segment is one visible part of its upper edge.
// A change in occlusion must never change the origin used to carry the cat.
struct Surface {
    internal readonly IntPtr Id;
    internal readonly Rectangle Frame, Segment;
    internal static readonly Surface Empty = new Surface();
    internal bool IsEmpty { get { return Id == IntPtr.Zero; } }
    internal int Left { get { return Segment.Left; } }
    internal int Right { get { return Segment.Right; } }
    internal int Top { get { return Segment.Top; } }

    internal Surface(IntPtr id, Rectangle frame) : this(id,frame,frame) {}
    Surface(IntPtr id, Rectangle frame, Rectangle segment) {
        Id = id;
        Frame = frame;
        Segment = segment;
    }

    internal bool Supports(double x, int width) {
        return x >= Left && x + width <= Right;
    }

    // Windows arrive front to back. Even a narrow popup can hide a ledge.
    internal static List<Surface> Visible(IList<Surface> windows, Rectangle area, int width, int height) {
        var result = new List<Surface>();
        var covered = new List<Rectangle>();
        foreach (var window in windows) {
            Rectangle rect = Rectangle.Intersect(area,window.Frame);
            if (rect.Width <= 0 || rect.Height <= 0) continue;
            if (rect.Width >= width && rect.Height >= 60 && rect.Top >= area.Top+height) {
                var parts = new List<Rectangle> { rect };
                foreach (var cover in covered) {
                    if (cover.Top > rect.Top || cover.Bottom <= rect.Top) continue;
                    for (int i=parts.Count-1; i>=0; i--) {
                        var part = parts[i];
                        if (!part.IntersectsWith(cover)) continue;
                        parts.RemoveAt(i);
                        if (cover.Left-part.Left >= width)
                            parts.Add(Rectangle.FromLTRB(part.Left,part.Top,cover.Left,part.Bottom));
                        if (part.Right-cover.Right >= width)
                            parts.Add(Rectangle.FromLTRB(cover.Right,part.Top,part.Right,part.Bottom));
                    }
                    if (parts.Count == 0) break;
                }
                foreach (var part in parts) result.Add(new Surface(window.Id,window.Frame,part));
            }
            covered.Add(rect);
            if (rect == area) break;
        }
        return result;
    }
}
