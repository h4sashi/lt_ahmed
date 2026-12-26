using System;

namespace SleepySailor.Economy
{
    /// <summary>Fans the equipped moves out from the takedown button: the first to its left, then 45 degrees further round for each.</summary>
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
            // Neighbours never touch, however large the tiles are made.
            return (float)Math.Max(configured, (Math.Max(50, tileSize) + 16) / (2 * Math.Sin(Math.PI / 8)));
        }
        public static Point Position(int index, int count, float configured, float tileSize)
        {
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            double radius = Radius(count, configured, tileSize);
            double angle = Math.PI - index * Math.PI / 4;
            return new Point(Math.Cos(angle) * radius, Math.Sin(angle) * radius);
        }
    }
}
