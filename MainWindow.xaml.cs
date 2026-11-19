using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Lab8.Core;
using Lab8.Geometry;
using Lab8.Rendering;

namespace Lab8;

public partial class MainWindow : Window
{
    private readonly Renderer renderer = new();
    private readonly Camera camera = new();
    private readonly List<Mesh> meshes = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private bool ready;
    private double previousTime;
    private bool Perspective => ProjectionBox.SelectedIndex == 1;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ready = true;
            CreateScene();
            previousTime = clock.Elapsed.TotalSeconds;
            timer.Start();
        };
        timer.Tick += Animate;
        Closed += (_, _) => timer.Stop();
    }

    private void CreateScene()
    {
        try
        {
            meshes.Clear();
            string name = ModelBox.SelectedIndex switch { 1 => "cube", 2 => "sphere", _ => "model" };
            meshes.Add(Models.Load(name));
            bool multipleObjects = ModelBox.SelectedIndex == 3;
            if (multipleObjects)
            {
                Mesh cube = Models.Load("cube");
                cube.Transform(Matrix4.Translation(1.2, 0.1, 0.5) * Matrix4.Rotation(1, 25));
                meshes.Add(cube);
                Mesh sphere = Models.Load("sphere");
                sphere.Transform(Matrix4.Translation(-1.1, -0.3, -0.7));
                meshes.Add(sphere);
            }
            ObjectBox.SelectedIndex = 0;
            ((ComboBoxItem)ObjectBox.Items[1]).IsEnabled = multipleObjects;
            ((ComboBoxItem)ObjectBox.Items[2]).IsEnabled = multipleObjects;
            Render();
        }
        catch (Exception ex) when (ex is System.IO.IOException or FormatException or ArgumentException)
        {
            timer.Stop();
            MessageBox.Show(this, ex.Message, "Ошибка загрузки модели", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Render()
    {
        if (!ready || meshes.Count == 0 || Viewport.ActualWidth < 1 || Viewport.ActualHeight < 1)
            return;
        // Ограничиваем только разрешение растра, сохраняя соотношение сторон.
        double ratio = Math.Min(1, 1000 / Math.Max(Viewport.ActualWidth, Viewport.ActualHeight));
        int width = Math.Max(1, (int)(Viewport.ActualWidth * ratio));
        int height = Math.Max(1, (int)(Viewport.ActualHeight * ratio));
        camera.SetOrbit(AzimuthSlider.Value, ElevationSlider.Value, Perspective, (double)width / height);
        SceneImage.Source = renderer.Render(meshes, camera, width, height,
            CullBox.IsChecked == true, WireframeBox.IsChecked == true, Perspective,
            ZBufferBox.IsChecked == true);
        Vec3 p = camera.Position, d = camera.Direction;
        CameraInfo.Text = $"Положение: ({p.X:F2}; {p.Y:F2}; {p.Z:F2})\n" +
                          $"Направление: ({d.X:F2}; {d.Y:F2}; {d.Z:F2})";
        Statistics.Text = $"Граней после отсечения: {renderer.VisibleFaces} / {renderer.TotalFaces}";
    }

    private void Animate(object? sender, EventArgs e)
    {
        double now = clock.Elapsed.TotalSeconds;
        double delta = Math.Min(now - previousTime, 0.1);
        previousTime = now;
        if (AnimateBox.IsChecked != true || meshes.Count == 0)
            return;
        double angle = 25 * delta;
        if (RotateCameraBox.IsChecked == true)
        {
            double azimuth = AzimuthSlider.Value + angle;
            AzimuthSlider.Value = azimuth > 180 ? azimuth - 360 : azimuth;
        }
        else
        {
            Mesh mesh = meshes[0];
            mesh.Transform(Matrix4.Around(mesh.Center, Matrix4.Rotation(1, angle)));
            Render();
        }
    }

    private void TransformClick(object sender, RoutedEventArgs e)
    {
        int index = ObjectBox.SelectedIndex;
        if (index < 0 || index >= meshes.Count)
            return;
        Mesh mesh = meshes[index];
        string action = (string)((Button)sender).Tag;
        Matrix4 operation;
        if (action.StartsWith("move"))
        {
            double step = action.EndsWith('+') ? 0.2 : -0.2;
            operation = Matrix4.Translation(action[4] == 'X' ? step : 0,
                action[4] == 'Y' ? step : 0, action[4] == 'Z' ? step : 0);
        }
        else if (action.StartsWith("rotate"))
        {
            int axis = action[^1] switch { 'X' => 0, 'Y' => 1, _ => 2 };
            operation = Matrix4.Around(mesh.Center, Matrix4.Rotation(axis, 10));
        }
        else
        {
            double factor = action == "larger" ? 1.1 : 1 / 1.1;
            Vec3 center = mesh.Center;
            double radius = mesh.Vertices.Max(p => (p - center).Length) * factor;
            if (radius < 0.05 || radius > 20)
                return;
            operation = Matrix4.Around(mesh.Center, Matrix4.Scaling(factor, factor, factor));
        }
        if (action.StartsWith("move") && mesh.Center.Length > 30)
        {
            MessageBox.Show(this, "Объект далеко от сцены. Нажмите «Сбросить сцену и обзор».");
            return;
        }
        mesh.Transform(operation);
        Render();
    }

    private void SceneChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ready)
            CreateScene();
    }

    private void ProjectionChanged(object sender, SelectionChangedEventArgs e) => Render();

    private void OptionsChanged(object sender, RoutedEventArgs e) => Render();
    private void ViewChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Render();
    private void ViewportChanged(object sender, SizeChangedEventArgs e) => Render();

    private void ResetClick(object sender, RoutedEventArgs e)
    {
        ready = false;
        AzimuthSlider.Value = 30;
        ElevationSlider.Value = 20;
        ready = true;
        CreateScene();
    }
}
