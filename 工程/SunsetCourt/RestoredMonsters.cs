using MegaCrit.Sts2.Core.Models;
// 从 2026-11-04 成品 DLL 反编译还原，不是原始文件。
using CrimsonSolitaire.Audio;
using CrimsonSolitaire.Monsters;
using CrimsonSolitaire.SunsetCourt.Powers;
using CrimsonSolitaire.Vfx;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace CrimsonSolitaire.SunsetCourt.Monsters;

public sealed class Ghost : SolitaireMonster
{
	private MoveState? _slip;

	private MoveState? _fade;

	private MoveState? _step;

	public override string SceneName => "ghost";

	public override int MinInitialHp => SolitaireMonster.Tough(ByAct(30, 40, 48), ByAct(26, 36, 42));

	public override int MaxInitialHp => MinInitialHp;

	private int SlipDamage => SolitaireMonster.Deadly(ByAct(5, 7, 9), ByAct(4, 6, 8));

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState slip = new MoveState("SLIP_MOVE", Slip, new SingleAttackIntent(SlipDamage));
		MoveState fade = new MoveState("FADE_MOVE", Fade, new BuffIntent())
		{
			MustPerformOnceBeforeTransitioning = true
		};
		MoveState step = new MoveState("STEP_MOVE", Step, new BuffIntent())
		{
			MustPerformOnceBeforeTransitioning = true
		};
		slip.FollowUpState = fade;
		fade.FollowUpState = slip;
		step.FollowUpState = slip;
		_slip = slip;
		_fade = fade;
		_step = step;
		return Chain(slip, fade, step);
	}

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();
		await ApplyPower<SlipThroughPower>(base.Creature, 1);
	}

	private async Task Slip(IReadOnlyList<Creature> targets)
	{
		await ClearVanish();
		await CreatureCmd.TriggerAnim(base.Creature, "Attack", AttackHitDelay);
		SolitaireSfx.Play("e_imp_sword_n");
		SolitaireFx.PlayOn(targets.FirstOrDefault((Creature creature) => creature.IsAlive) ?? base.Creature, "common_hit_01");
		await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), targets, SlipDamage, ValueProp.Unblockable | ValueProp.Move, base.Creature);
		PointFade();
	}

	private void PointFade()
	{
		if (_slip != null && _fade != null && _step != null)
		{
			_slip.FollowUpState = (OtherAllies().Any() ? _fade : _step);
		}
	}

	internal void NoteAllyDown()
	{
		if (!base.IsPerformingMove && !OtherAllies().Any() && _step != null && !(base.NextMove.Id != "FADE_MOVE"))
		{
			SetMoveImmediate(_step, forceTransition: true);
		}
	}

	internal static void NoteGhostDown(Creature fallen)
	{
		if (fallen.CombatState == null)
		{
			return;
		}
		foreach (Creature ally in fallen.CombatState.GetTeammatesOf(fallen))
		{
			if (ally.IsAlive)
			{
				if (ally.Monster is Ghost ghost)
				{
					ghost.NoteAllyDown();
				}
				else if (ally.Monster is GhostLeader leader)
				{
					leader.NoteAllyDown();
				}
			}
		}
	}

	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		await base.AfterDeath(choiceContext, creature, source, wasRemovalPrevented, deathAnimLength);
		if (creature == base.Creature && !wasRemovalPrevented)
		{
			NoteGhostDown(base.Creature);
		}
	}

	private async Task Fade(IReadOnlyList<Creature> targets)
	{
		PlayCast();
		await Hide();
	}

	private async Task Step(IReadOnlyList<Creature> targets)
	{
		PlayCast();
		await ApplyPower<BladeDancePower>(base.Creature, 1);
	}

	private async Task Hide()
	{
		if (OtherAllies().Any())
		{
			await ApplyPower<VanishPower>(base.Creature, 1);
		}
		else
		{
			await ApplyPower<BladeDancePower>(base.Creature, 1);
		}
	}

	private async Task Hush(IReadOnlyList<Creature> targets)
	{
		await ClearVanish();
		PlayCast();
		await GainBlock(6);
	}

	private async Task ClearVanish()
	{
		VanishPower vanish = base.Creature.GetPower<VanishPower>();
		if (vanish != null)
		{
			await PowerCmd.Remove(vanish);
		}
	}

	public override CreatureAnimator GenerateAnimator(MegaSprite controller)
	{
		AnimState idle = new AnimState("Idle", isLooping: true);
		CreatureAnimator creatureAnimator = new CreatureAnimator(idle, controller);
		creatureAnimator.AddAnyState("Idle", idle);
		creatureAnimator.AddAnyState("Attack", new AnimState("Move_End")
		{
			NextState = idle
		});
		creatureAnimator.AddAnyState("Hit", new AnimState("Move_Begin")
		{
			NextState = idle
		});
		creatureAnimator.AddAnyState("Dead", new AnimState("Die"));
		return creatureAnimator;
	}
}

public sealed class SlipThroughPower : ModPowerTemplate
{
	public override PowerAssetProfile AssetProfile => new PowerAssetProfile("res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png", "res://CrimsonSolitaire/dark_age/images/powers/vanish_power.png");

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;
}
