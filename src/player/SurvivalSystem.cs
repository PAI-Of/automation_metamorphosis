using Godot;
using System;
using System.Numerics;

public partial class SurvivalSystem : Node
{
	private float Health = 100.0f;
	private float Stamina = 100;
	private float Hunger = 100f;
	private int Toxicity = 0;
	private float ToxicityDamage = 0f;
	private float MinimumHealthReserved = 1f;
	private Timer node_Timer;
	float Starvation = 1.0f; // 1.25 if toxicity >= 1 | Bad health requires more food!

	[Export] public float REGENERATION_SPEED = 1.0f;
	[Export] public float HUNGER_FOR_REGEN = 1.0f;
	[Export] public float VOID_DEATH_Y = -10.0f;

	[Signal]
	public delegate void PlayerDiedEventHandler(string reason);

	private CharacterBody3D PlayerBody;
	bool IsDead = false;

	private string LastDamageReason = "Died due to starvation";

	public override void _Process(double delta)
	{
		if (IsDead)
			return;

		if (Health <= 0.0f)
		{
			TriggerDeath(LastDamageReason);
			return;
		}

		if (Toxicity >= 1)
		{
			Starvation = 1.25f;
		}

		if (Toxicity == 4)
		{
			GiveDamage(1.0f * (float)delta, "Died due to toxicity");
		}

		if (Hunger <= 0.0f)
		{
			GiveDamage(0.5f * (float)delta, "Died due to starvation");
		}

		if (Health < 100f && Hunger > 0f)
		{
			TryRegeneration((float)delta);
		}

		if (PlayerBody == null || !IsInstanceValid(PlayerBody))
		{
			PlayerBody = GetParent() as CharacterBody3D
				?? GetTree().GetFirstNodeInGroup("player") as CharacterBody3D;
		}

		if (PlayerBody != null && PlayerBody.GlobalPosition.Y <= VOID_DEATH_Y)
		{
			TriggerDeath("Void has consumed you.");
			return;
		}
	}

	private void TriggerDeath(string reason)
	{
		if (IsDead)
			return;

		Health = 0.0f;
		IsDead = true;
		EmitSignal(SignalName.PlayerDied, reason);
	}

	public void TryRegeneration(float delta)
	{
		if (Health >= 100f || Hunger <= 0f)
			return;

		float restored = Mathf.Min(
			REGENERATION_SPEED * delta,
			100f - Health
		);

		Health += restored;
	}

	public float GetHealth()
	{
		return Health;
	}

	public float GetStamina()
	{
		return Stamina;
	}

	public float GetHungerLevel()
	{
		return Hunger;
	}

	public int GetToxicity()
	{
		return Toxicity;
	}


	// setters

	public void GiveDamage(float damage, string reason = "Reason")
	{
		if (damage <= 0.0 || IsDead)
		{
			return;
		}	

		LastDamageReason = reason;
		Health -= damage;

		if (Health <= 0.0f)
		{
			TriggerDeath(reason);
		}
	}
	
	public enum ACTION
	{
		Sprint,
		Jump
	}

	public void PerformedAction(ACTION action, float delta)
	{
		float staminaCost = 0f;
		if (action == ACTION.Sprint)
		{
			staminaCost = 10f * delta;
		}
		else if (action == ACTION.Jump)
		{
			staminaCost = 10f;
		}

		float hungerCost = staminaCost / 5f * Starvation;
		Stamina = Mathf.Clamp(Stamina - staminaCost, 0f, 100f);
		Hunger = Mathf.Max(Hunger - hungerCost, 0f);
	}

	public void RestoreStamina(float delta)
	{
		if (Hunger <= 0f || Stamina >= 100f)
			return;

		float restored = Mathf.Min(10f * delta, 100f - Stamina);
		Stamina = Mathf.Min(Stamina + restored, 100f);
	}

	public void AddNutrition(int nutrition)
	{
		Hunger += nutrition;
	}


	public void GiveToxicity(int level)
	{
		Toxicity = Mathf.Clamp(Toxicity + level, 0, 4);

		/* revised Toxicity System: 
			- Faster hunger consumption 
			- Movement Distraction
			- Vigellente
			- Deathcall
		*/
	}

	public void Reset()
	{
		Health = 100.0f;
		Stamina = 100.0f;
		Hunger = 100.0f;
		Toxicity = 0;
		Starvation = 1.0f;
		LastDamageReason = "Died due to starvation";
		IsDead = false;
	}

	public (float Health, float Stamina, float Hunger, int Toxicity) GetPlayerStats()
	{
		return (Health, Stamina, Hunger, Toxicity);
	}

	public void SetPlayerStats(float health, float stamina, float hunger, int toxicity)
	{
		Health = Mathf.Clamp(health, 0.0f, 100.0f);
		Stamina = Mathf.Clamp(stamina, 0.0f, 100.0f);
		Hunger = Mathf.Clamp(hunger, 0.0f, 100.0f);
		Toxicity = Mathf.Clamp(toxicity, 0, 4);
		Starvation = Toxicity >= 1 ? 1.25f : 1.0f;
		IsDead = Health <= 0.0f;
	}

	public override void _Ready()
	{
		PlayerBody = GetParent() as CharacterBody3D
			?? GetTree().GetFirstNodeInGroup("player") as CharacterBody3D;
	}
}
