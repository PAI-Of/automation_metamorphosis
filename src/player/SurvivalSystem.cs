using Godot;
using System;

/*

GetHealth();
GiveDamage(damage);

// no set stamina or set hunger
// because: when we perform action it deducts hunger and stamina both.

GetStamina();
GetHungerLevel();

PerformedAction(action);

GetToxicity();
GiveToxicity(level, time);

GetPlayerStats();
*/

public partial class SurvivalSystem : Node
{
	private float Health = 100.0f;
	private float Stamina = 100;
	private float Hunger = 100f;
	private int Toxicity = 0;
	private float ToxicityDamage = 0f;
	private float MinimumHealthReserved = 1f;
	private Timer node_Timer;

	[Signal]
	public delegate void PlayerDiedEventHandler();

    public override void _Process(double delta)
	{
		if (GetHealth() == 0.0f)
		{
			EmitSignal(SignalName.PlayerDied);
		}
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

	public void GiveDamage(float damage)
	{
		Health -= damage;
	}
	
	public enum ACTION
	{
		Sprint,
		Jump
	}

	public void PerformedAction(ACTION action, float delta)
	{
		if (action == ACTION.Sprint)
		{
			Stamina -= 10f * delta;
		} else if (action == ACTION.Jump)
		{
			Stamina -= 10;
		}
		Stamina = Mathf.Clamp(Stamina, 0f, 100f);
	}

	public void RestoreStamina(float delta)
	{
		if (Hunger > 0f && Stamina < 100f)
		{
			float restored = Mathf.Min(10f * delta, 100f - Stamina);
			float hungerCost = restored / 5f;

			Stamina += restored;
			Hunger = Mathf.Max(0f, Hunger - hungerCost);
		}
	}

	public void AddNutrition(int nutrition)
	{
		Hunger += nutrition;
	}


	public void GiveToxicity(int level)
	{
		Toxicity = Mathf.Clamp(Toxicity + level, 0, 4);

		/* revised Toxicity System: 
			- Movement Distraction
			- Vigellente
			- Deathcall
			- Faster hunger consumption 
		*/
	}

	public (float Health, float Stamina, float Hunger, int Toxicity) GetPlayerStats()
	{
		return (Health, Stamina, Hunger, Toxicity);
	}

	public override void _Ready()
	{
		// apparently forgot to remove this one!
	}
}
