using Lab8.Core;

namespace Lab8.Rendering;

public sealed class ZBuffer
{
    public int Width { get; }
    public int Height { get; }
    public int[] Pixels { get; }
    public double[] Depth { get; }

    public ZBuffer(int width, int height)
    {
        Width = width;
        Height = height;
        Pixels = new int[width * height];
        Depth = new double[width * height];
        Array.Fill(Pixels, unchecked((int)0xFF202630));
        Array.Fill(Depth, double.PositiveInfinity);
    }

    private static double Edge(Vec3 a, Vec3 b, double x, double y) =>
        (b.X - a.X) * (y - a.Y) - (b.Y - a.Y) * (x - a.X);

    public void DrawTriangle(Vec3 a, Vec3 b, Vec3 c, int color, bool useZBuffer = true)
    {
        double area = Edge(a, b, c.X, c.Y);
        if (Math.Abs(area) < 1e-10)
            return;

        int minX = (int)Math.Clamp(Math.Floor(Math.Min(a.X, Math.Min(b.X, c.X))), 0, Width - 1);
        int maxX = (int)Math.Clamp(Math.Ceiling(Math.Max(a.X, Math.Max(b.X, c.X))), 0, Width - 1);
        int minY = (int)Math.Clamp(Math.Floor(Math.Min(a.Y, Math.Min(b.Y, c.Y))), 0, Height - 1);
        int maxY = (int)Math.Clamp(Math.Ceiling(Math.Max(a.Y, Math.Max(b.Y, c.Y))), 0, Height - 1);

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                // Барицентрические веса в центре пикселя.
                double wa = Edge(b, c, x + 0.5, y + 0.5) / area;
                double wb = Edge(c, a, x + 0.5, y + 0.5) / area;
                double wc = 1 - wa - wb;
                if (wa < -1e-10 || wb < -1e-10 || wc < -1e-10)
                    continue;

                // Интерполируется z ПОСЛЕ проекции (NDC), не мировая глубина.
                double z = wa * a.Z + wb * b.Z + wc * c.Z;
                int index = y * Width + x;
                // Лекция 10, слайды 31–32: сохраняем ближайший фрагмент.
                if (z >= 0 && z <= 1 && (!useZBuffer || z < Depth[index]))
                {
                    if (useZBuffer)
                        Depth[index] = z;
                    Pixels[index] = color;
                }
            }
        }
    }
}
