using System;

namespace SleepySailor.Economy
{
    /// <summary>Keep a constant gap between equipped moves instead of spreading two across a quarter-circle.</summary>
    public static class TakedownFanLayout
    {
        public readonly struct Point
        {
            public readonly float X, Y;
            public Point(double x, double y) { X = (float)x; Y = (float)y; }
        }
        public static float Radius(int count, float configured, float tileSize)
        {
            if (count < 1 || count > TakedownLoadout.Capacity) throw new ArgumentOutOfRangeException(nameof(count));
            double size = Math.Max(50, tileSize), spacing = size + 16;
            if (count == 1) return (float)Math.Min(Math.Max(configured, size), size * 1.3);
            double minimum = spacing / (2 * Math.Sin(Math.PI / 8));
            return (float)Math.Max(minimum, count == 2 ? Math.Min(configured, size * 1.75) : configured);
        }
        public static Point Position(int index, int count, float configured, float tileSize)
        {
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            double radius = Radius(count, configured, tileSize);
            double step = 2 * Math.Asin((Math.Max(50, tileSize) + 16) / (2 * radius));
            double angle = Math.PI * .75 + ((count - 1) * .5 - index) * step;
            return new Point(Math.Cos(angle) * radius, Math.Sin(angle) * radius);
        }
    }
}
