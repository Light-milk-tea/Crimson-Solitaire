// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
using CrimsonSolitaire.Audio;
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

	public abstract string SceneName { get; }

	protected virtual string SceneDirectory => "res://CrimsonSolitaire/dark_age/scenes/creature_visuals/";

	protected virtual string DeathClip => "b_enemy_dead_n";

	protected virtual float AttackHitDelay => 0.35f;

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

	protected static int Tough(int ascension, int normal)
	{
		return AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, ascension, normal);
	}

	protected static int Deadly(int ascension, int normal)
	{
		return AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, ascension, normal);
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

	protected Task Strike(int damage, int hits = 1, string animation = "Attack", float? hitDelay = null, string? sfx = null, string effect = "common_enemy_hit_01", string? startEffect = null, string? flightEffect = null)
	{
		if (startEffect != null)
		{
			SolitaireFx.PlayOn(base.Creature, startEffect);
		}
		float travelTime = hitDelay ?? AttackHitDelay;
		if (flightEffect != null)
		{
			Creature victim = base.CombatState?.GetOpponentsOf(base.Creature).FirstOrDefault((Creature creature) => creature.IsAlive);
			if (victim != null)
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
		string effectName = HitEffect(effect, sfx);
		attack = attack.FromMonster(this).WithAttackerAnim(animation, hitDelay ?? AttackHitDelay).WithHitFx()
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
		return attack.Execute(null);
	}

	// 没有专门指定命中特效的招式，按音效里的武器类型挑一个，不再全用同一团白光。
	private static string HitEffect(string effect, string? sfx)
	{
		if (effect is not ("common_enemy_hit_01" or "common_hit_01"))
		{
			return effect;
		}
		return sfx switch
		{
			"e_imp_sword_n" or "e_imp_sword_h" => "crowns_attack_01_hit",
			"e_imp_general_w" or "e_atk_gopro_1" or "e_imp_katar_n" => "sotidm_attack_01_hit",
			"e_imp_saw_n" or "e_atk_saw_n_1" => "bigbo_attack_01_hit",
			"e_imp_arrow_n" => "sotisp_attack_01_hit",
			"e_imp_grenade_n" => "mocock_attack_01_hit",
			"e_imp_mortar_n" => "mortar_attack_01_hit",
			_ => effect
		};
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
			await CreatureCmd.TriggerAnim(base.Creature, animation, AttackHitDelay);
			if (sfx != null)
			{
				SolitaireSfx.Play(sfx);
			}
			Creature victim = targets.FirstOrDefault((Creature creature) => creature.IsAlive);
			if (victim != null)
			{
				SolitaireFx.PlayOn(victim, HitEffect(effect, sfx));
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
			return base.CombatState.GetOpponentsOf(base.Creature).Any(test);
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
