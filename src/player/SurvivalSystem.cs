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
	private int HungerLevel = 0;
	private int Toxicity = 0;
	private float ToxicityDamage = 0f;
	private float MinimumHealthReserved = 1f;
	private Timer node_Timer;

	public float GetHealth()
	{
		return Health;
	}

	public float GetStamina()
	{
		return Stamina;
	}

	public int GetHungerLevel()
	{
		return HungerLevel;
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
		Stamina = Mathf.MoveToward(Stamina, 100f, 10f * delta);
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

	public (float Health, float Stamina, int HungerLevel, int Toxicity) GetPlayerStats()
	{
		return (Health, Stamina, HungerLevel, Toxicity);
	}

	public override void _Ready()
	{
		// apparently forgot to remove this one!
	}
}
