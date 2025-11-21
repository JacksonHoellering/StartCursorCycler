using System;
using System.Collections.Generic;
using System.Drawing;

namespace StartCursorCycler
{
    /// <summary>
    /// Generates animated cursor images with fire effects.
    /// </summary>
    public static class CursorGenerator
    {
        private const int CursorSize = 1024;

        /// <summary>
        /// Generates a set of cursor frames showing fire at varying intensities.
        /// intensity ranges from 0.0 (no fire) to 1.0 (maximum fire).
        /// </summary>
        public static List<Bitmap> GenerateFireCursorFrames(double intensity)
        {
            var frames = new List<Bitmap>();

            // Generate animation frames
            int frameCount = Math.Max(2, (int)(intensity * 4) + 2);
            for (int f = 0; f < frameCount; f++)
            {
                var frame = new Bitmap(CursorSize, CursorSize);
                using (Graphics g = Graphics.FromImage(frame))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                    // Draw arrow cursor
                    DrawArrowCursor(g);

                    // Draw simple fire circles
                    DrawSimpleFire(g, f, frameCount, intensity);
                }
                frames.Add(frame);
            }

            return frames;
        }

        private static void DrawArrowCursor(Graphics g)
        {
            // Standard arrow cursor shape - scaled 50x
            Point[] arrowPoints = new Point[]
            {
                new Point(0, 0),
                new Point(500, 600),
                new Point(200, 300)
            };

            using (Brush brush = new SolidBrush(Color.Black))
            {
                g.FillPolygon(brush, arrowPoints);
            }

            using (Pen pen = new Pen(Color.White, 8f))
            {
                g.DrawPolygon(pen, arrowPoints);
            }
        }

        private static void DrawSimpleFire(Graphics g, int frameIndex, int totalFrames, double intensity)
        {
            if (intensity < 0.05)
                return;

            // Determine colors based on intensity
            Color redColor = Color.FromArgb((int)(intensity * 220), 220, 20, 0);
            Color orangeColor = Color.FromArgb((int)(intensity * 240), 255, 100, 0);
            Color yellowColor = Color.FromArgb((int)(intensity * 255), 255, 200, 0);

            // Draw animated circles to look like fire - scaled 50x
            float wobble = (float)Math.Sin(frameIndex * 0.5) * 75f;

            // Yellow inner circles (hottest)
            using (Brush yellowBrush = new SolidBrush(yellowColor))
            {
                g.FillEllipse(yellowBrush, 600 + wobble, 500, 300, 300);
                g.FillEllipse(yellowBrush, 800 + wobble, 700, 250, 250);
            }

            // Orange middle circles
            using (Brush orangeBrush = new SolidBrush(orangeColor))
            {
                g.FillEllipse(orangeBrush, 500 + wobble, 400, 500, 500);
                g.FillEllipse(orangeBrush, 700 + wobble, 600, 400, 400);
            }

            // Red outer circles
            using (Brush redBrush = new SolidBrush(redColor))
            {
                g.FillEllipse(redBrush, 400 + wobble, 300, 700, 700);
                g.FillEllipse(redBrush, 600 + wobble, 500, 600, 600);
            }
        }
    }
}