using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Lab8.Core;

namespace Lab8.Rendering;

public sealed class Renderer
{
    public int VisibleFaces { get; private set; }
    public int TotalFaces { get; private set; }

    public ImageSource Render(IReadOnlyList<Mesh> meshes, Camera camera, int width, int height,
        bool culling, bool wireframe, bool perspective, bool useZBuffer = true)
    {
        var buffer = new ZBuffer(width, height);
        var drawing = new DrawingGroup();
        using DrawingContext context = drawing.Open();
        context.DrawRectangle(new SolidColorBrush(Color.FromRgb(32, 38, 48)), null,
            new Rect(0, 0, width, height));
        context.PushClip(new RectangleGeometry(new Rect(0, 0, width, height)));
        var pen = new Pen(Brushes.LightSkyBlue, 1);
        VisibleFaces = 0;
        TotalFaces = 0;

        for (int model = 0; model < meshes.Count; model++)
        {
            Mesh mesh = meshes[model];
            Vec3[] view = mesh.Vertices.Select(camera.ViewMatrix.Transform).ToArray();
            for (int f = 0; f < mesh.Faces.Count; f++)
            {
                Face face = mesh.Faces[f];
                TotalFaces++;
                Vec3 direction = perspective
                    ? mesh.Vertices[face.Indices[0]] - camera.Position
                    : camera.Direction;
                if (culling && !BackFaceCulling.IsFrontFacing(face.Normal, direction))
                    continue;
                VisibleFaces++;
                List<Vec3> polygon = face.Indices.Select(i => view[i]).ToList();
                polygon = ClipDepth(polygon, Camera.Near, true);
                polygon = ClipDepth(polygon, Camera.Far, false);
                if (polygon.Count < 3)
                    continue;
                Vec3[] screen = polygon.Select(p =>
                {
                    Vec3 ndc = camera.ProjectionMatrix.Transform(p);
                    return new Vec3((ndc.X + 1) * width / 2,
                        (1 - ndc.Y) * height / 2, ndc.Z);
                }).ToArray();

                if (wireframe)
                {
                    for (int i = 0; i < screen.Length; i++)
                    {
                        Vec3 a = screen[i], b = screen[(i + 1) % screen.Length];
                        context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
                    }
                }
                else
                {
                    // Один сплошной цвет на объект, без оттенков отдельных граней.
                    int color = ObjectColor(model);
                    for (int i = 1; i < screen.Length - 1; i++)
                        buffer.DrawTriangle(screen[0], screen[i], screen[i + 1], color, useZBuffer);
                }
            }
        }
        context.Pop();
        if (wireframe)
            return new DrawingImage(drawing);

        return BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null,
            buffer.Pixels, width * 4);
    }

    private static int ObjectColor(int model)
    {
        return (model % 3) switch
        {
            0 => unchecked((int)0xFF4187DC),
            1 => unchecked((int)0xFFE15F46),
            _ => unchecked((int)0xFF46BE64)
        };
    }

    // Отсечение ДО деления на w: грань, пересекающая плоскость камеры,
    // не должна исчезать целиком или давать деление на ноль.
    private static List<Vec3> ClipDepth(List<Vec3> input, double plane, bool keepGreater)
    {
        var output = new List<Vec3>();
        if (input.Count == 0)
            return output;
        Vec3 a = input[^1];
        bool Inside(Vec3 p) => keepGreater ? p.Z >= plane : p.Z <= plane;
        foreach (Vec3 b in input)
        {
            if (Inside(a) != Inside(b))
            {
                double t = (plane - a.Z) / (b.Z - a.Z);
                output.Add(a + (b - a) * t);
            }
            if (Inside(b))
                output.Add(b);
            a = b;
        }
        return output;
    }
}
