using MegaCrit.Sts2.Core.Localization;
using CrimsonSolitaire.Audio;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.Vfx;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System;

namespace CrimsonSolitaire.Monsters;

public abstract class SolitaireMonster : ModMonsterTemplate
{
	public int OpeningOffset { get; set; }

	// 同场的同伴倒下时涨多少力量，由遭遇指定。
	public int Sworn { get; set; }

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();
		if (Sworn > 0)
		{
			await ApplyPower<SwornPower>(base.Creature, Sworn);
		}
	}

	public abstract string SceneName { get; }

	protected virtual string SceneDirectory => "res://CrimsonSolitaire/dark_age/scenes/creature_visuals/";

	protected virtual string DeathClip => "b_enemy_dead_n";

	protected virtual float AttackHitDelay => HitTimes.Find(SceneName, "Attack")?.Delay ?? 0.35f;

	private float HitDelayOf(string animation) => HitTimes.Find(SceneName, animation)?.Delay ?? AttackHitDelay;

	// 播一个动作，等到它打中人的那一刻。
	protected async Task Swing(string animation, float? hitDelay = null)
	{
		await CreatureCmd.TriggerAnim(base.Creature, animation, 0f);
		if (hitDelay == null && HitTimes.Find(SceneName, animation) is { } timing)
		{
			HitTimes.Retime(base.Creature, timing);
		}
		float delay = hitDelay ?? HitDelayOf(animation);
		await Cmd.CustomScaledWait(Mathf.Min(delay * 0.5f, 0.25f), delay);
	}

	public override MonsterAssetProfile AssetProfile => new MonsterAssetProfile(SceneDirectory + SceneName + ".tscn");

	public override bool HasDeathSfx => false;

	protected int ActIndex => RunManager.Instance.DebugOnlyGetState()?.CurrentActIndex ?? 2;

	protected bool IsStrengthened
	{
		get
		{
			if (base.IsMutable)
			{
				return (base.Creature.GetPower<StrengthPower>()?.Amount ?? 0) > 0;
			}
			return false;
		}
	}

	private bool _wounded;

	// 首领下半场的分界。跌破一次半血就算数，之后回血也不退回上半场。
	protected bool Wounded => _wounded |= base.IsMutable && base.Creature.CurrentHp * 2 <= base.Creature.MaxHp;

	protected static int Tough(int ascension, int normal)
	{
		return AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, ascension, normal);
	}

	protected static int Deadly(int ascension, int normal)
	{
		return AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, ascension, normal);
	}

	// 恐惧模式下首领的额外数值。
	protected static int Dread(int extra)
	{
		return AscensionHelper.IsDread() ? extra : 0;
	}

	protected int ByAct(int act1, int act2, int act3)
	{
		return ActIndex switch
		{
			0 => act1, 
			1 => act2, 
			_ => act3, 
		};
	}

	protected async Task Strike(int damage, int hits = 1, string animation = "Attack", float? hitDelay = null, string? sfx = null, string effect = "common_enemy_hit_01", string? startEffect = null, string? flightEffect = null)
	{
		if (startEffect != null)
		{
			SolitaireFx.PlayOn(base.Creature, startEffect);
		}
		float travelTime = hitDelay ?? HitDelayOf(animation);
		if (flightEffect != null)
		{
			foreach (Creature victim in base.CombatState?.PlayerCreatures.Where((Creature creature) => creature.IsAlive).ToList() ?? [])
			{
				SolitaireFx.Fly(base.Creature, victim, flightEffect, travelTime);
			}
		}
		AttackCommand attack = DamageCmd.Attack(damage);
		if (hits > 1)
		{
			attack = attack.WithHitCount(hits).OnlyPlayAnimOnce();
		}
		string? clip = sfx;
		string effectName = HitEffects.Pick(SceneName, effect, sfx);
		attack = attack.FromMonster(this).WithAttackerAnim(animation, travelTime).WithHitFx()
			.WithHitVfxNode(delegate(Creature target)
			{
				SolitaireFx.PlayOn(target, effectName);
				return new Node2D();
			});
		if (clip != null)
		{
			attack = attack.BeforeDamage(delegate
			{
				SolitaireSfx.Play(clip);
				return Task.CompletedTask;
			});
		}
		if (hitDelay == null && HitTimes.Find(SceneName, animation) is { Retimed: true })
		{
			await Swing(animation);
			attack = attack.WithNoAttackerAnim();
		}
		await attack.Execute(null);
	}

	// 增益、格挡、蓄力这类不出手的招式共用的起手。
	protected void PlayCast()
	{
		SolitaireSfx.Play("e_skill_buff");
		BodyMotion.Cast(base.Creature);
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		await base.AfterDamageReceived(choiceContext, target, result, props, dealer, cardSource);
		if (target == base.Creature && result.UnblockedDamage > 0 && !props.HasFlag(ValueProp.SkipHurtAnim))
		{
			BodyMotion.Flinch(target, result.UnblockedDamage);
		}
	}

	protected Task GainBlock(int amount)
	{
		return CreatureCmd.GainBlock(base.Creature, amount, ValueProp.Move, null);
	}

	protected static bool BlockBelow(IEnumerable<Creature> targets, int threshold)
	{
		return targets.Any((Creature creature) => creature.IsAlive && creature.Block < threshold);
	}

	protected async Task Pierce(IReadOnlyList<Creature> targets, int damage, int hits = 1, string animation = "Attack", string? sfx = null, string effect = "common_hit_01")
	{
		for (int hit = 0; hit < hits; hit++)
		{
			if (!targets.Any((Creature creature) => creature.IsAlive))
			{
				break;
			}
			await Swing(animation);
			if (sfx != null)
			{
				SolitaireSfx.Play(sfx);
			}
			foreach (Creature victim in targets.Where((Creature creature) => creature.IsAlive).ToList())
			{
				SolitaireFx.PlayOn(victim, HitEffects.Pick(SceneName, effect, sfx));
			}
			await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), targets, damage, ValueProp.Unblockable | ValueProp.Move, base.Creature);
		}
	}

	protected Task ApplyPower<TPower>(Creature target, int amount) where TPower : PowerModel
	{
		return PowerCmd.Apply<TPower>(new ThrowingPlayerChoiceContext(), target, amount, base.Creature, null);
	}

	protected Task ApplyPower<TPower>(IEnumerable<Creature> targets, int amount) where TPower : PowerModel
	{
		return PowerCmd.Apply<TPower>(new ThrowingPlayerChoiceContext(), targets, amount, base.Creature, null);
	}

	protected Task ApplyStrength(int amount)
	{
		return PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), base.Creature, amount, base.Creature, null);
	}

	internal IReadOnlyList<Creature> OtherAllies()
	{
		if (!base.IsMutable)
		{
			return Array.Empty<Creature>();
		}
		return (from creature in base.CombatState.GetTeammatesOf(base.Creature)
			where creature.IsAlive && creature != base.Creature
			select creature).ToList();
	}

	protected async Task GiveBlock(IEnumerable<Creature> creatures, int amount)
	{
		foreach (Creature creature in creatures)
		{
			if (creature.IsAlive)
			{
				await CreatureCmd.GainBlock(creature, amount, ValueProp.Move, null);
			}
		}
	}

	internal async Task RefreshIntent()
	{
		if (base.IsMutable && base.Creature.IsAlive)
		{
			NCreature node = base.Creature.GetCreatureNode();
			if (node != null)
			{
				await node.RefreshIntents();
			}
		}
	}

	protected async Task RefreshAllyIntents()
	{
		foreach (Creature item in OtherAllies())
		{
			if (item.Monster is SolitaireMonster monster)
			{
				await monster.RefreshIntent();
			}
		}
	}

	protected bool AnyOpponent(Func<Creature, bool> test)
	{
		if (base.IsMutable && base.CombatState != null)
		{
			return base.CombatState.PlayerCreatures.Any(test);
		}
		return false;
	}

	protected MonsterMoveStateMachine Chain(MonsterState start, params MonsterState[] states)
	{
		int num = 1;
		List<MonsterState> list = new List<MonsterState>(num);
		CollectionsMarshal.SetCount(list, num);
		Span<MonsterState> span = CollectionsMarshal.AsSpan(list);
		int index = 0;
		span[index] = start;
		List<MonsterState> all = list;
		foreach (MonsterState state in states)
		{
			if (!all.Contains(state))
			{
				all.Add(state);
			}
		}
		for (int i = 0; i < all.Count; i++)
		{
			if (all[i] is MoveState { FollowUpState: not null } move && !all.Contains(move.FollowUpState))
			{
				all.Add(move.FollowUpState);
			}
		}
		MonsterState cursor = start;
		for (int j = 0; j < OpeningOffset; j++)
		{
			if (!(cursor is MoveState { FollowUpState: not null } move2))
			{
				break;
			}
			cursor = move2.FollowUpState;
		}
		return new MonsterMoveStateMachine(all, cursor);
	}

	protected MonsterMoveStateMachine RandomCycle(string branchId, params MoveState[] moves)
	{
		RandomBranchState branch = new RandomBranchState(branchId);
		MoveState[] array = moves;
		foreach (MoveState move in array)
		{
			branch.AddBranch(move, MoveRepeatType.CannotRepeat, 1f);
			move.FollowUpState = branch;
		}
		MoveState opening = moves[OpeningOffset % moves.Length];
		array = moves;
		int i = 1 + array.Length;
		List<MonsterState> list = new List<MonsterState>(i);
		CollectionsMarshal.SetCount(list, i);
		Span<MonsterState> span = CollectionsMarshal.AsSpan(list);
		int num = 0;
		MoveState[] array2 = array;
		foreach (MoveState moveState in array2)
		{
			span[num] = moveState;
			num++;
		}
		span[num] = branch;
		return new MonsterMoveStateMachine(list, opening);
	}

	// 图鉴里也会真的执行招式，那里没有战场，不能叫人。
	protected bool CanSummon => base.CombatState != null && base.CombatState.IsLiveCombat();

	// 没起名字的招式是内部变体，不在图鉴里列出来。名字在 tools/move_names.py。
	protected override bool ShouldShowMoveInBestiary(string moveStateId)
	{
		return GetBestiaryMoveName(moveStateId.EndsWith("_MOVE") ? moveStateId[..^5] : moveStateId).Exists();
	}

	// 图鉴按固定的动作名找倒下动画，本作骨骼的命名不同，这里自己补上。
	public override List<BestiaryMonsterMove> GenerateBestiaryMoveList(NCreatureVisuals? creatureVisuals)
	{
		List<BestiaryMonsterMove> moves = base.GenerateBestiaryMoveList(creatureVisuals);
		moves.Add(BestiaryMonsterMove.FromAction(new LocString("bestiary", "ACTION_NAME.die"), delegate
		{
			SolitaireSfx.Play(DeathClip);
			return CreatureCmd.TriggerAnim(base.Creature, "Dead", 0f);
		}).StopOtherSfx());
		return moves;
	}

	public override CreatureAnimator GenerateAnimator(MegaSprite controller)
	{
		return Clips(controller, "Idle", "Attack", "Die");
	}

	protected static CreatureAnimator Clips(MegaSprite controller, string idleName, string attackName, string dieName)
	{
		AnimState idle = new AnimState(idleName, isLooping: true);
		CreatureAnimator creatureAnimator = new CreatureAnimator(idle, controller);
		creatureAnimator.AddAnyState("Idle", idle);
		creatureAnimator.AddAnyState("Attack", new AnimState(attackName)
		{
			NextState = idle
		});
		creatureAnimator.AddAnyState("Dead", new AnimState(dieName));
		return creatureAnimator;
	}

	protected static AnimState AddClip(CreatureAnimator animator, AnimState? next, string trigger, string clip, bool loop = false)
	{
		AnimState state = new AnimState(clip, loop);
		if (!loop)
		{
			state.NextState = next;
		}
		animator.AddAnyState(trigger, state);
		return state;
	}

	public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (creature == base.Creature && !wasRemovalPrevented)
		{
			SolitaireSfx.Play(DeathClip);
		}
		return base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
	}
}
