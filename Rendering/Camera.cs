using Lab8.Core;

namespace Lab8.Rendering;

public sealed class Camera
{
    public Vec3 Position { get; private set; }
    public Vec3 Direction { get; private set; }
    public Matrix4 ViewMatrix { get; private set; } = Matrix4.Translation(0, 0, 0);
    public Matrix4 ProjectionMatrix { get; private set; } = Matrix4.Translation(0, 0, 0);
    public const double Near = 0.1;
    public const double Far = 100;

    public void SetOrbit(double azimuth, double elevation, bool perspective, double aspect)
    {
        double a = azimuth * Math.PI / 180;
        double e = elevation * Math.PI / 180;
        Position = new Vec3(8 * Math.Cos(e) * Math.Sin(a), 8 * Math.Sin(e),
            8 * Math.Cos(e) * Math.Cos(a));
        Direction = (new Vec3() - Position).Normalized();
        Vec3 right = Vec3.Cross(Direction, new Vec3(0, 1, 0)).Normalized();
        Vec3 up = Vec3.Cross(right, Direction);
        // В координатах камеры положительный z направлен в сцену.
        ViewMatrix = new Matrix4(new double[,]
        {
            { right.X, right.Y, right.Z, -Vec3.Dot(right, Position) },
            { up.X, up.Y, up.Z, -Vec3.Dot(up, Position) },
            { Direction.X, Direction.Y, Direction.Z, -Vec3.Dot(Direction, Position) },
            { 0, 0, 0, 1 }
        });

        // Лекция 9, слайды 32–33: (x,y) или (x/z,y/z).
        // w=z даёт перспективное деление в Matrix4.Transform.
        double scale = 1 / Math.Tan(45 * Math.PI / 360);
        ProjectionMatrix = perspective
            ? new Matrix4(new double[,]
            {
                { scale / aspect, 0, 0, 0 }, { 0, scale, 0, 0 },
                { 0, 0, Far / (Far - Near), -Near * Far / (Far - Near) },
                { 0, 0, 1, 0 }
            })
            : new Matrix4(new double[,]
            {
                { 1 / (3.2 * aspect), 0, 0, 0 }, { 0, 1 / 3.2, 0, 0 },
                { 0, 0, 1 / (Far - Near), -Near / (Far - Near) },
                { 0, 0, 0, 1 }
            });
    }
}
