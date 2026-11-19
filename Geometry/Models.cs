using System.Globalization;
using System.IO;
using Lab8.Core;

namespace Lab8.Geometry;

public static class Models
{
    public static Mesh Load(string name)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Models", name + ".obj");
        var vertices = new List<Vec3>();
        var faces = new List<Face>();
        foreach (string line in File.ReadLines(path))
        {
            string[] parts = line.Split('#')[0].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                continue;
            if (parts[0] == "v")
            {
                double Number(int i) => double.Parse(parts[i], CultureInfo.InvariantCulture);
                vertices.Add(new Vec3(Number(1), Number(2), Number(3)));
            }
            else if (parts[0] == "f")
            {
                faces.Add(new Face(parts.Skip(1)
                    .Select(p => int.Parse(p.Split('/')[0], CultureInfo.InvariantCulture) - 1).ToArray()));
            }
        }

        var mesh = new Mesh(name, vertices, faces);
        mesh.OrientClosedOutward();
        Vec3 center = mesh.Center;
        double size = mesh.Vertices.Max(p => (p - center).Length);
        mesh.Transform(Matrix4.Scaling(1.6 / size, 1.6 / size, 1.6 / size) *
                       Matrix4.Translation(-center.X, -center.Y, -center.Z));
        return mesh;
    }
}
