using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;

namespace CrimsonSolitaire.Vfx;

// 播放从官方客户端提取的粒子特效。数据由 tools/client_vfx.py 生成，算法与那里的预览一致。
internal static class SolitaireFx
{
    private const string Root = "res://CrimsonSolitaire/ak/vfx/";

    // 官方特效的一个世界单位在本作画面上的像素。
    private const float UnitPx = 210f;

    // 原特效是给全屏战场用的，单张贴图最大只放到这么大。
    private const float MaxSpritePx = 760f;

    private const float RateWindow = 0.5f;

    private static readonly HashSet<string> Reported = [];

    private static readonly Dictionary<string, Layer[]> Loaded = [];

    private static readonly CanvasItemMaterial Glow = new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

    private sealed class Layer
    {
        public required Texture2D Texture;
        public bool Add;
        public float[] St = [];
        public float[] Tint = [];
        public float[] Pos = [];
        public Vector3 Axis;
        public float Stretch;
        public float[] Delay = [];
        public float Duration;
        public float[] Life = [];
        public float[] Speed = [];
        public float[] Size = [];
        public float[] Rot = [];
        public float[] Spin = [];
        public float[][] Color = [];
        public (float At, float[] Count)[] Bursts = [];
        public float Rate;
        public int ShapeType;
        public float ShapeRadius;
        public float ShapeAngle;
        public float[][]? Fade;
        public float[]? Grow;
        public float[]? Drag;
        public Sheet? Sheet;
    }

    private sealed class Sheet
    {
        public int X;
        public int Y;
        public int Row;
        public int Cells;
        public float Cycles;
        public float[] Start = [];
        public float[] Frames = [];
        public float[]? Pick;
    }

    private sealed class Particle
    {
        public required Layer Layer;
        public required Sprite2D Sprite;
        public float Born;
        public float Life;
        public float Size;
        public float Rot;
        public float Spin;
        public float Speed;
        public float Pick;
        public Vector2 Dir;
        public Vector2 Start;
        public Color Tint;
        public Rect2 Region;
        public bool Done;
    }

    public static void PlayOn(Creature target, string effectName)
    {
        if (TestMode.IsOn || string.IsNullOrEmpty(effectName))
        {
            return;
        }

        try
        {
            NCreature? body = target.GetCreatureNode();
            Control? container = target.GetVfxContainer();
            if (body == null || container == null || !GodotObject.IsInstanceValid(body))
            {
                return;
            }

            Vector2 at = body.VfxSpawnPosition;
            Play(container, effectName, at, at, 0f);
        }
        catch (Exception exception)
        {
            Report($"无法播放 {effectName}：{exception.Message}");
        }
    }

    // 从出手的人飞到挨打的人。
    public static void Fly(Creature from, Creature to, string effectName, float seconds)
    {
        if (TestMode.IsOn || seconds <= 0f)
        {
            return;
        }

        try
        {
            NCreature? origin = from.GetCreatureNode();
            NCreature? destination = to.GetCreatureNode();
            Control? container = to.GetVfxContainer() ?? from.GetVfxContainer();
            if (origin == null || destination == null || container == null)
            {
                return;
            }

            Play(container, effectName, origin.VfxSpawnPosition, destination.VfxSpawnPosition, seconds);
        }
        catch (Exception exception)
        {
            Report($"无法飞行 {effectName}：{exception.Message}");
        }
    }

    private static void Play(Control container, string effectName, Vector2 from, Vector2 to, float flight)
    {
        Layer[] layers = Load(effectName);
        if (layers.Length == 0)
        {
            return;
        }

        Node2D root = new() { ZIndex = 20 };
        container.AddChild(root);
        root.GlobalPosition = Vector2.Zero;

        // 弹道占整段蓄力的后半程，前半程是抬手。
        float launch = flight * 0.45f;
        float airtime = flight - launch;
        List<Particle> particles = [];
        float end = 0f;
        foreach (Layer layer in layers)
        {
            foreach (float born in Births(layer, airtime))
            {
                float along = airtime > 0f ? Math.Clamp(born / airtime, 0f, 1f) : 0f;
                Particle particle = Emit(layer, from.Lerp(to, along), launch + born);
                root.AddChild(particle.Sprite);
                particles.Add(particle);
                end = Math.Max(end, particle.Born + particle.Life);
            }
        }

        if (particles.Count == 0)
        {
            root.QueueFree();
            return;
        }

        Tween tween = root.CreateTween();
        tween.TweenMethod(Callable.From<float>(now => Step(particles, now)), 0f, end, end);
        tween.TweenCallback(Callable.From(root.QueueFree));
    }

    private static IEnumerable<float> Births(Layer layer, float airtime)
    {
        float delay = Between(layer.Delay);
        if (airtime <= 0f)
        {
            foreach ((float at, float[] count) in layer.Bursts)
            {
                int total = Math.Min(24, (int)MathF.Round(Between(count)));
                for (int i = 0; i < total; i++)
                {
                    yield return delay + at;
                }
            }
        }

        // 弹道沿途一直喷，其余特效只喷开头一小段。
        float window = airtime > 0f ? airtime : Math.Min(layer.Duration, RateWindow);
        float rate = airtime > 0f ? Math.Max(layer.Rate, 24f) : layer.Rate;
        int emitted = Math.Min(24, (int)MathF.Round(rate * window));
        for (int i = 0; i < emitted; i++)
        {
            yield return (airtime > 0f ? 0f : delay) + (window * i / emitted);
        }
    }

    private static Particle Emit(Layer layer, Vector2 at, float born)
    {
        float spread = layer.ShapeType switch
        {
            0 or 1 or 2 or 3 => MathF.PI,
            4 or 7 or 8 or 9 => Mathf.DegToRad(Math.Min(90f, layer.ShapeAngle)),
            _ => 0f
        };
        float theta = spread * MathF.Sqrt(Random.Shared.NextSingle());
        float phi = Random.Shared.NextSingle() * MathF.Tau;
        Vector3 axis = layer.Axis;
        Vector3 side = Math.Abs(axis.Z) < 0.99f ? new Vector3(-axis.Y, axis.X, 0f).Normalized() : Vector3.Right;
        Vector3 up = axis.Cross(side);
        Vector3 around = (side * MathF.Cos(phi)) + (up * MathF.Sin(phi));
        Vector3 direction = (axis * MathF.Cos(theta)) + (around * MathF.Sin(theta));
        Vector2 start = new(layer.Pos[0], layer.Pos[1]);
        if (layer.ShapeType >= 0)
        {
            float radius = layer.ShapeRadius * MathF.Sqrt(Random.Shared.NextSingle());
            start += new Vector2(around.X, around.Y) * radius;
        }

        float mix = Random.Shared.NextSingle();
        float[][] colors = layer.Color;
        Color color = colors.Length == 2
            ? ToColor(colors[0]).Lerp(ToColor(colors[1]), mix)
            : ToColor(colors[(int)(mix * colors.Length) % colors.Length]);

        Texture2D texture = layer.Texture;
        Rect2 region = new(layer.St[2] * texture.GetWidth(), layer.St[3] * texture.GetHeight(), layer.St[0] * texture.GetWidth(), layer.St[1] * texture.GetHeight());
        if (region.Size.X < 1f || region.Size.Y < 1f)
        {
            region = new Rect2(0f, 0f, texture.GetWidth(), texture.GetHeight());
        }

        Sprite2D sprite = new()
        {
            Texture = texture,
            Centered = true,
            Visible = false,
            RegionEnabled = true,
            RegionRect = region
        };
        if (layer.Add)
        {
            sprite.Material = Glow;
        }

        // 原特效朝右打，这里出手的都在右边，左右翻过来。
        return new Particle
        {
            Layer = layer,
            Sprite = sprite,
            Born = born,
            Life = Math.Max(0.02f, Between(layer.Life)),
            Size = Between(layer.Size),
            Rot = Between(layer.Rot),
            Spin = Between(layer.Spin),
            Speed = Between(layer.Speed),
            Pick = Random.Shared.NextSingle(),
            Dir = new Vector2(-direction.X, -direction.Y),
            Start = at + (new Vector2(-start.X, -start.Y) * UnitPx),
            Tint = color * ToColor(layer.Tint),
            Region = region
        };
    }

    private static void Step(List<Particle> particles, float now)
    {
        foreach (Particle particle in particles)
        {
            if (particle.Done || now < particle.Born)
            {
                continue;
            }

            Sprite2D sprite = particle.Sprite;
            float age = now - particle.Born;
            if (age > particle.Life)
            {
                sprite.Visible = false;
                particle.Done = true;
                continue;
            }

            Layer layer = particle.Layer;
            float progress = age / particle.Life;
            float pixels = Math.Min(MaxSpritePx, particle.Size * UnitPx * (layer.Grow != null ? Sample(layer.Grow, progress) : 1f));
            Color color = particle.Tint;
            if (layer.Fade != null)
            {
                color *= SampleColor(layer.Fade, progress);
            }

            sprite.Visible = pixels >= 1f && color.A > 0.004f;
            if (!sprite.Visible)
            {
                continue;
            }

            Rect2 region = layer.Sheet != null ? Cell(layer.Sheet, particle, progress) : particle.Region;
            sprite.RegionRect = region;
            sprite.Modulate = color;
            sprite.GlobalPosition = particle.Start + (particle.Dir * Travel(particle, age) * UnitPx);
            sprite.Rotation = layer.Stretch > 0f ? particle.Dir.Angle() : particle.Rot + (particle.Spin * age);
            sprite.Scale = new Vector2(pixels * (layer.Stretch > 0f ? layer.Stretch : 1f) / region.Size.X, pixels / region.Size.Y);
        }
    }

    private static float Travel(Particle particle, float age)
    {
        float speed = particle.Speed;
        float[]? drag = particle.Layer.Drag;
        if (drag == null || Math.Abs(speed) <= drag[0])
        {
            return speed * age;
        }

        float limit = MathF.CopySign(drag[0], speed);
        float decay = -30f * MathF.Log(Math.Max(0.001f, 1f - Math.Min(0.99f, drag[1])));
        return (limit * age) + ((speed - limit) * (1f - MathF.Exp(-decay * age)) / decay);
    }

    private static Rect2 Cell(Sheet sheet, Particle particle, float progress)
    {
        float start = Mathf.Lerp(sheet.Start[0], sheet.Start[1], particle.Pick);
        float frame = sheet.Pick != null ? Mathf.Lerp(sheet.Pick[0], sheet.Pick[1], particle.Pick) : Sample(sheet.Frames, progress);
        int index = (int)((start + (frame * sheet.Cycles)) * sheet.Cells) % sheet.Cells;
        int column = sheet.Row == -1 ? index % sheet.X : index;
        int row = sheet.Row switch
        {
            -1 => index / sheet.X,
            -2 => (int)(particle.Pick * sheet.Y) % sheet.Y,
            _ => sheet.Row
        };
        Vector2 size = particle.Region.Size / new Vector2(sheet.X, sheet.Y);
        return new Rect2(particle.Region.Position + (size * new Vector2(column, row)), size);
    }

    private static Layer[] Load(string effectName)
    {
        if (Loaded.TryGetValue(effectName, out Layer[]? known) && known.All(layer => GodotObject.IsInstanceValid(layer.Texture)))
        {
            return known;
        }

        string path = Root + effectName + ".json";
        if (!Godot.FileAccess.FileExists(path))
        {
            Report("缺少特效 " + path);
            return [];
        }

        using JsonDocument document = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
        List<Layer> layers = [];
        foreach (JsonElement node in document.RootElement.GetProperty("layers").EnumerateArray())
        {
            string name = node.GetProperty("tex").GetString()!;
            Texture2D? texture = ResourceLoader.Load<Texture2D>(Root + "tex/" + name + ".png", cacheMode: ResourceLoader.CacheMode.Reuse);
            if (texture == null)
            {
                Report("缺少特效贴图 " + name);
                continue;
            }

            JsonElement shape = node.GetProperty("shape");
            float[] axis = Numbers(node.GetProperty("axis"));
            layers.Add(new Layer
            {
                Texture = texture,
                Add = node.GetProperty("add").GetBoolean(),
                St = Numbers(node.GetProperty("st")),
                Tint = Numbers(node.GetProperty("tint")),
                Pos = Numbers(node.GetProperty("pos")),
                Axis = new Vector3(axis[0], axis[1], axis[2]),
                Stretch = node.GetProperty("stretch").GetSingle(),
                Delay = Numbers(node.GetProperty("delay")),
                Duration = node.GetProperty("duration").GetSingle(),
                Life = Numbers(node.GetProperty("life")),
                Speed = Numbers(node.GetProperty("speed")),
                Size = Numbers(node.GetProperty("size")),
                Rot = Numbers(node.GetProperty("rot")),
                Spin = node.TryGetProperty("spin", out JsonElement spin) ? Numbers(spin) : [0f, 0f],
                Color = Table(node.GetProperty("color")),
                Bursts = node.GetProperty("bursts").EnumerateArray().Select(burst => (burst.GetProperty("t").GetSingle(), Numbers(burst.GetProperty("n")))).ToArray(),
                Rate = node.GetProperty("rate").GetSingle(),
                ShapeType = shape.GetProperty("type").GetInt32(),
                ShapeRadius = shape.GetProperty("radius").GetSingle(),
                ShapeAngle = shape.GetProperty("angle").GetSingle(),
                Fade = node.TryGetProperty("fade", out JsonElement fade) ? Table(fade) : null,
                Grow = node.TryGetProperty("grow", out JsonElement grow) ? Numbers(grow) : null,
                Drag = node.TryGetProperty("drag", out JsonElement drag) ? Numbers(drag) : null,
                Sheet = node.TryGetProperty("sheet", out JsonElement sheet) ? ReadSheet(sheet) : null
            });
        }

        return Loaded[effectName] = layers.ToArray();
    }

    private static Sheet ReadSheet(JsonElement sheet)
    {
        return new Sheet
        {
            X = sheet.GetProperty("x").GetInt32(),
            Y = sheet.GetProperty("y").GetInt32(),
            Row = sheet.GetProperty("row").GetInt32(),
            Cells = sheet.GetProperty("cells").GetInt32(),
            Cycles = sheet.GetProperty("cycles").GetSingle(),
            Start = Numbers(sheet.GetProperty("start")),
            Frames = Numbers(sheet.GetProperty("frames")),
            Pick = sheet.TryGetProperty("pick", out JsonElement pick) ? Numbers(pick) : null
        };
    }

    private static float[] Numbers(JsonElement array) => array.EnumerateArray().Select(item => item.GetSingle()).ToArray();

    private static float[][] Table(JsonElement array) => array.EnumerateArray().Select(Numbers).ToArray();

    private static float Between(float[] range) => range[0] + ((range[1] - range[0]) * Random.Shared.NextSingle());

    private static float Sample(float[] table, float progress)
    {
        float at = Math.Clamp(progress, 0f, 1f) * (table.Length - 1);
        int index = Math.Min((int)at, table.Length - 2);
        return Mathf.Lerp(table[index], table[index + 1], at - index);
    }

    private static Color SampleColor(float[][] table, float progress)
    {
        float at = Math.Clamp(progress, 0f, 1f) * (table.Length - 1);
        int index = Math.Min((int)at, table.Length - 2);
        return ToColor(table[index]).Lerp(ToColor(table[index + 1]), at - index);
    }

    private static Color ToColor(float[] value) => new(value[0], value[1], value[2], value[3]);

    private static void Report(string message)
    {
        if (Reported.Add(message))
        {
            Log.Warn("[CrimsonSolitaire] " + message, 2);
        }
    }
}
