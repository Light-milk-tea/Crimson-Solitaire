using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CrimsonBench;

// 把每只怪单独画到透明画布上，量待机时真正占的像素，并存一张图。原版怪也量，用来对照体型。
public static partial class Bench
{
    private static async Task MeasureBodies()
    {
        const int width = 1800, height = 1400, footX = 900, footY = 1150;
        SubViewport canvas = new()
        {
            Size = new Vector2I(width, height),
            TransparentBg = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            Disable3D = true
        };
        Tree.Root.AddChild(canvas);
        HashSet<string> seen = [];
        foreach (EncounterModel encounter in ModelDb.AllEncounters.ToList())
        {
            foreach (MonsterModel monster in encounter.AllPossibleMonsters.ToList())
            {
                if (_config.Only.Length > 0 && !_config.Only.Any(monster.Id.Entry.Contains))
                {
                    continue;
                }

                string id = monster.Id.Entry;
                if (!seen.Add(id + encounter.RoomType) || (_config.Only.Length > 0 && !_config.Only.Any(id.Contains)))
                {
                    continue;
                }

                NCreatureVisuals visuals = monster.CreateVisuals();
                try
                {
                    canvas.AddChild(visuals);
                    visuals.Position = new Vector2(footX, footY);
                    if (visuals.SpineBody != null)
                    {
                        CheckClips(id, monster, visuals.SpineBody);
                        visuals.SetUpSkin(monster);
                    }

                    Rect2I total = new();
                    for (int sample = 0; sample < 4; sample++)
                    {
                        await Wait(0.25);
                        await Tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                        using Image image = canvas.GetTexture().GetImage();
                        Rect2I used = image.GetUsedRect();
                        total = sample == 0 ? used : total.Merge(used);
                        if (sample == 0)
                        {
                            image.SavePng($"{_config.Out}/{id}.png");
                        }
                    }

                    Write(new
                    {
                        kind = "body",
                        id,
                        scene = monster.GetType().GetProperty("SceneName", BindingFlags.Instance | BindingFlags.Public)?.GetValue(monster) as string ?? "",
                        room = encounter.RoomType.ToString(),
                        encounter = encounter.Id.Entry,
                        left = total.Position.X - footX,
                        right = total.End.X - footX,
                        up = footY - total.Position.Y,
                        down = total.End.Y - footY,
                        bounds = $"{visuals.Bounds.Position.X:0},{visuals.Bounds.Position.Y:0},{visuals.Bounds.Size.X:0},{visuals.Bounds.Size.Y:0}",
                        intent = visuals.IntentPosition.Position.Y,
                        scale = visuals.Body.Scale.Y
                    });
                }
                catch (Exception exception)
                {
                    Write(new { kind = "error", id, error = exception.Message });
                }

                visuals.QueueFree();
                await Frames(2);
            }
        }

        canvas.QueueFree();
    }

    // 每个能触发的动作，骨骼里都得有。缺了游戏只写一行警告，怪就站着不动把人打了。
    private static void CheckClips(string id, MonsterModel monster, MegaSprite body)
    {
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        CreatureAnimator animator = monster.GenerateAnimator(body);
        List<string> missing = [];
        HashSet<AnimState> visited = [];
        Queue<(string, AnimState)> pending = [];
        pending.Enqueue(("开场", (AnimState)typeof(CreatureAnimator).GetField("_currentState", hidden)!.GetValue(animator)!));
        pending.Enqueue(("", (AnimState)typeof(CreatureAnimator).GetField("_anyState", hidden)!.GetValue(animator)!));
        List<string> triggers = [];
        while (pending.TryDequeue(out (string Path, AnimState State) item))
        {
            if (!visited.Add(item.State))
            {
                continue;
            }

            if (item.State.Id != "anyState" && !body.HasAnimation(item.State.Id))
            {
                missing.Add($"{item.Path}={item.State.Id}");
            }

            if (item.State.NextState is { } next)
            {
                pending.Enqueue((item.Path + ">", next));
            }

            System.Collections.IDictionary branches = (System.Collections.IDictionary)typeof(AnimState).GetField("_triggerBranchedStates", hidden)!.GetValue(item.State)!;
            foreach (System.Collections.DictionaryEntry entry in branches)
            {
                triggers.Add((string)entry.Key);
                foreach (object branch in (System.Collections.IEnumerable)entry.Value!)
                {
                    pending.Enqueue(((string)entry.Key, (AnimState)branch.GetType().GetField("state")!.GetValue(branch)!));
                }
            }
        }

        List<string> clips = [];
        try
        {
            foreach (Variant clip in body.GetSkeleton()!.GetData().BoundObject.Call("get_animations").AsGodotArray())
            {
                clips.Add(clip.AsGodotObject().Call("get_name").AsString());
            }
        }
        catch (Exception)
        {
            // 只是给人看的清单，读不出来不影响核对。
        }

        string scene = monster.GetType().GetProperty("SceneName", BindingFlags.Instance | BindingFlags.Public)?.GetValue(monster) as string ?? "";
        Write(new { kind = "clips", id, scene, missing, triggers, clips });
    }
}
