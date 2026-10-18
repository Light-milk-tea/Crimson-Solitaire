using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.TestSupport;

namespace CrimsonSolitaire.Vfx;

internal static class SolitaireFx
{
    private const string Root = "res://CrimsonSolitaire/ak/vfx/";
    private const float WorldUnitPx = 277.77777f;

    private static readonly HashSet<string> Reported = [];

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

            string path = Root + effectName + ".json";
            if (!Godot.FileAccess.FileExists(path))
            {
                Report("缺少特效 " + path);
                return;
            }

            using JsonDocument document = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
            Transform2D transform = body.GetGlobalTransform();
            float unitPx = WorldUnitPx * Math.Abs(transform.Scale.Y);
            if (unitPx < 8f)
            {
                unitPx = 80f;
            }

            Vector2 at = body.VfxSpawnPosition;
            foreach (JsonElement node in document.RootElement.GetProperty("nodes").EnumerateArray())
            {
                if (!node.TryGetProperty("ps", out JsonElement particle))
                {
                    continue;
                }

                if (!particle.TryGetProperty("render", out JsonElement render) || !render.TryGetProperty("enabled", out JsonElement enabled) || !enabled.GetBoolean())
                {
                    continue;
                }

                if (!render.TryGetProperty("mat", out JsonElement material) || !material.TryGetProperty("tex", out JsonElement textureName))
                {
                    continue;
                }

                int count = BurstCount(particle);
                if (count <= 0)
                {
                    continue;
                }

                Spawn(container, at, unitPx, textureName.GetString(), material, particle, render, count);
            }
        }
        catch (Exception exception)
        {
            Report($"无法播放 {effectName}：{exception.Message}");
        }
    }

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

            if (!TryFirstSprite(effectName, out SpriteLook? look) || look == null)
            {
                return;
            }

            Vector2 start = origin.VfxSpawnPosition;
            Vector2 end = destination.VfxSpawnPosition;
            Vector2 delta = end - start;
            Sprite2D sprite = new()
            {
                Texture = look.Texture,
                Centered = true,
                Modulate = look.Tint,
                Rotation = delta.Angle(),
                Scale = ScaleFor(look.Width, 90f, 0.55f, true),
                ZIndex = 30
            };
            if (look.HasFrame)
            {
                sprite.RegionEnabled = true;
                sprite.RegionRect = look.Frame;
            }

            if (look.Additive)
            {
                sprite.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
            }

            container.AddChild(sprite);
            sprite.GlobalPosition = start;
            Tween tween = sprite.CreateTween();
            tween.TweenProperty(sprite, "global_position", end, seconds);
            tween.TweenCallback(Callable.From(sprite.QueueFree));
        }
        catch (Exception exception)
        {
            Report($"无法飞行 {effectName}：{exception.Message}");
        }
    }

    private sealed class SpriteLook
    {
        public required Texture2D Texture { get; init; }

        public required bool Additive { get; init; }

        public required Color Tint { get; init; }

        public required bool HasFrame { get; init; }

        public required Rect2 Frame { get; init; }

        public required float Width { get; init; }
    }

    private static bool TryFirstSprite(string effectName, out SpriteLook? look)
    {
        look = null;
        string path = Root + effectName + ".json";
        if (!Godot.FileAccess.FileExists(path))
        {
            Report("缺少特效 " + path);
            return false;
        }

        using JsonDocument document = JsonDocument.Parse(Godot.FileAccess.GetFileAsString(path));
        foreach (JsonElement node in document.RootElement.GetProperty("nodes").EnumerateArray())
        {
            if (!node.TryGetProperty("ps", out JsonElement particle) || !particle.TryGetProperty("render", out JsonElement render))
            {
                continue;
            }

            if (!render.TryGetProperty("enabled", out JsonElement enabled) || !enabled.GetBoolean())
            {
                continue;
            }

            if (!render.TryGetProperty("mat", out JsonElement material) || !material.TryGetProperty("tex", out JsonElement textureName))
            {
                continue;
            }

            string? name = textureName.GetString();
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            Texture2D? texture = ResourceLoader.Load<Texture2D>(Root + "tex/" + name + ".png", cacheMode: ResourceLoader.CacheMode.Reuse);
            if (texture == null)
            {
                continue;
            }

            bool hasFrame = false;
            Rect2 frame = default;
            float width = Math.Max(1, texture.GetWidth());
            if (material.TryGetProperty("st", out JsonElement st) && st.GetArrayLength() >= 4)
            {
                float scaleX = st[0].GetSingle();
                float scaleY = st[1].GetSingle();
                float offsetX = st[2].GetSingle();
                float offsetY = st[3].GetSingle();
                if (scaleX < 0.99f || scaleY < 0.99f || offsetX > 0.01f || offsetY > 0.01f)
                {
                    hasFrame = true;
                    float textureWidth = texture.GetWidth();
                    float textureHeight = texture.GetHeight();
                    frame = new Rect2(offsetX * textureWidth, offsetY * textureHeight, Math.Max(1f, scaleX * textureWidth), Math.Max(1f, scaleY * textureHeight));
                    if (scaleX is > 0f and < 0.99f)
                    {
                        width = Math.Max(1f, textureWidth * scaleX);
                    }
                }
            }

            look = new SpriteLook
            {
                Texture = texture,
                Additive = material.TryGetProperty("blend", out JsonElement blend) && blend.GetString() == "add",
                Tint = Tint(material),
                HasFrame = hasFrame,
                Frame = frame,
                Width = width
            };
            return true;
        }

        return false;
    }

    private static void Spawn(Node container, Vector2 at, float unitPx, string? textureName, JsonElement material, JsonElement particle, JsonElement render, int count)
    {
        if (string.IsNullOrEmpty(textureName))
        {
            return;
        }

        Texture2D? texture = ResourceLoader.Load<Texture2D>(Root + "tex/" + textureName + ".png", cacheMode: ResourceLoader.CacheMode.Reuse);
        if (texture == null)
        {
            Report("缺少特效贴图 " + textureName);
            return;
        }

        float life = RandomScalar(particle, "life", 0.2f);
        bool additive = material.TryGetProperty("blend", out JsonElement blend) && blend.GetString() == "add";
        Color tint = Tint(material);
        float startSize = Scalar(particle, "size", 1f);
        float endSize = EndSize(particle, startSize);
        bool stretch = render.TryGetProperty("mode", out JsonElement mode) && mode.GetInt32() == 1;
        float speed = Scalar(particle, "speed", 0f);
        float textureWidth = FrameWidth(texture, material);

        for (int i = 0; i < count; i++)
        {
            float size = RandomScalar(particle, "size", startSize);
            Sprite2D sprite = new()
            {
                Texture = texture,
                Centered = true,
                Modulate = tint,
                GlobalPosition = at,
                Rotation = Random.Shared.NextSingle() * MathF.Tau,
                Scale = ScaleFor(textureWidth, unitPx, size, stretch),
                ZIndex = 20
            };
            ApplyFrame(sprite, texture, material);
            if (additive)
            {
                sprite.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
            }

            container.AddChild(sprite);
            sprite.GlobalPosition = at;
            Tween tween = sprite.CreateTween();
            tween.SetParallel(true);
            tween.TweenProperty(sprite, "modulate:a", 0f, life);
            tween.TweenProperty(sprite, "scale", ScaleFor(textureWidth, unitPx, endSize, stretch), life);
            Vector2 drift = RandomOffset(speed, unitPx);
            if (drift != Vector2.Zero)
            {
                tween.TweenProperty(sprite, "global_position", at + drift, life);
            }

            tween.Chain().TweenCallback(Callable.From(sprite.QueueFree));
        }
    }

    private static void ApplyFrame(Sprite2D sprite, Texture2D texture, JsonElement material)
    {
        if (!material.TryGetProperty("st", out JsonElement frame) || frame.GetArrayLength() < 4)
        {
            return;
        }

        float scaleX = frame[0].GetSingle();
        float scaleY = frame[1].GetSingle();
        float offsetX = frame[2].GetSingle();
        float offsetY = frame[3].GetSingle();
        if (scaleX > 0.99f && scaleY > 0.99f && offsetX < 0.01f && offsetY < 0.01f)
        {
            return;
        }

        float width = texture.GetWidth();
        float height = texture.GetHeight();
        sprite.RegionEnabled = true;
        sprite.RegionRect = new Rect2(offsetX * width, offsetY * height, Math.Max(1f, scaleX * width), Math.Max(1f, scaleY * height));
    }

    private static float FrameWidth(Texture2D texture, JsonElement material)
    {
        if (material.TryGetProperty("st", out JsonElement frame) && frame.GetArrayLength() >= 1)
        {
            float scaleX = frame[0].GetSingle();
            if (scaleX is > 0f and < 0.99f)
            {
                return Math.Max(1f, texture.GetWidth() * scaleX);
            }
        }

        return Math.Max(1, texture.GetWidth());
    }

    private static int BurstCount(JsonElement particle)
    {
        if (!particle.TryGetProperty("bursts", out JsonElement bursts))
        {
            return 0;
        }

        int total = 0;
        foreach (JsonElement burst in bursts.EnumerateArray())
        {
            if (burst.TryGetProperty("n", out JsonElement number))
            {
                total += (int)MathF.Round(Scalar(number, 0f));
            }
        }

        float rate = Scalar(particle, "rate", 0f);
        float duration = Scalar(particle, "duration", 0f);
        if (rate > 0f && duration > 0f)
        {
            total += (int)MathF.Round(rate * MathF.Min(duration, 0.35f));
        }

        return Math.Clamp(total, 0, 24);
    }

    private static float RandomScalar(JsonElement owner, string property, float fallback)
    {
        if (!owner.TryGetProperty(property, out JsonElement value) || value.ValueKind != JsonValueKind.Object)
        {
            return Scalar(owner, property, fallback);
        }

        float start = value.TryGetProperty("a", out JsonElement amount) ? amount.GetSingle() : fallback;
        if (value.TryGetProperty("m", out JsonElement mode) && mode.GetInt32() == 2 && value.TryGetProperty("b", out JsonElement end))
        {
            float other = end.GetSingle();
            return start + ((other - start) * Random.Shared.NextSingle());
        }

        return start;
    }

    private static float Scalar(JsonElement owner, string property, float fallback)
    {
        return owner.TryGetProperty(property, out JsonElement value) ? Scalar(value, fallback) : fallback;
    }

    private static float Scalar(JsonElement value, float fallback)
    {
        if (value.ValueKind == JsonValueKind.Number)
        {
            return value.GetSingle();
        }

        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("a", out JsonElement amount))
        {
            return amount.GetSingle();
        }

        return fallback;
    }

    private static float EndSize(JsonElement particle, float start)
    {
        if (!particle.TryGetProperty("size", out JsonElement size))
        {
            return start;
        }

        if (size.TryGetProperty("m", out JsonElement mode) && mode.GetInt32() == 2 && size.TryGetProperty("b", out JsonElement end))
        {
            return end.GetSingle();
        }

        return start;
    }

    private static Vector2 ScaleFor(float textureWidth, float unitPx, float size, bool stretch)
    {
        float pixels = Math.Max(4f, unitPx * size) / textureWidth;
        return new Vector2(stretch ? pixels * 2.2f : pixels, pixels);
    }

    private static Vector2 RandomOffset(float speed, float unitPx)
    {
        if (speed <= 0f)
        {
            return Vector2.Zero;
        }

        float angle = Random.Shared.NextSingle() * MathF.Tau;
        float distance = speed * unitPx * 0.08f;
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
    }

    private static Color Tint(JsonElement material)
    {
        if (!material.TryGetProperty("tint", out JsonElement tint) || tint.GetArrayLength() < 4)
        {
            return Colors.White;
        }

        return new Color(tint[0].GetSingle(), tint[1].GetSingle(), tint[2].GetSingle(), tint[3].GetSingle());
    }

    private static void Report(string message)
    {
        if (Reported.Add(message))
        {
            Log.Warn("[CrimsonSolitaire] " + message, 2);
        }
    }
}
