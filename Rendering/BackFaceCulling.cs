using Lab8.Core;

namespace Lab8.Rendering;

public static class BackFaceCulling
{
    public static bool IsFrontFacing(Vec3 normal, Vec3 direction) =>
        Vec3.Dot(normal, direction) < -1e-10;
}
