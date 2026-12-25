using System.Windows;
using System.Windows.Media;

namespace Industrial_FlowCtrl_Kit
{
    public static class OrthogonalRouter
    {
        private const double Stub = 28;
        private const double ArrowLength = 10;
        private const double ArrowHalfWidth = 4.2;

        public static IReadOnlyList<Point> CreatePoints(Point start, Point end)
        {
            if (end.Y >= start.Y + Stub)
            {
                var midY = (start.Y + end.Y) / 2;
                return new[]
                {
                    start,
                    new Point(start.X, midY),
                    new Point(end.X, midY),
                    end
                };
            }

            var channelY = start.Y + Stub;
            var approachY = end.Y - Stub;
            var midX = (start.X + end.X) / 2;
            return new[]
            {
                start,
                new Point(start.X, channelY),
                new Point(midX, channelY),
                new Point(midX, approachY),
                new Point(end.X, approachY),
                end
            };
        }

        public static StreamGeometry CreateGeometry(Point start, Point end)
        {
            var points = CreatePoints(start, end).ToList();
            var tip = points[^1];
            var previous = points[^2];
            var direction = tip - previous;
            if (direction.Length < 0.001)
            {
                direction = new Vector(0, 1);
            }

            direction.Normalize();
            var normal = new Vector(-direction.Y, direction.X);
            var arrowBase = tip - direction * ArrowLength;
            points[^1] = arrowBase;

            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(points[0], false, false);
                for (var i = 1; i < points.Count; i++)
                {
                    context.LineTo(points[i], true, true);
                }

                context.BeginFigure(tip, true, true);
                context.LineTo(arrowBase + normal * ArrowHalfWidth, true, true);
                context.LineTo(arrowBase - normal * ArrowHalfWidth, true, true);
            }

            geometry.Freeze();
            return geometry;
        }
    }
}
