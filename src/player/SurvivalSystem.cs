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
	private int Stamina = 100;
	private int HungerLevel = 0;
	private int Toxicity = 0;
	private float ToxicityDamage = 0f;
	private float MinimumHealthReserved = 1f;
	private Timer node_Timer;

	public float GetHealth()
	{
		return Health;
	}

	public int GetStamina()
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
	
	public void TMP_REM_STAM(int stamina)
	{
		Stamina -= stamina;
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

	public (float Health, int Stamina, int HungerLevel, int Toxicity) GetPlayerStats()
	{
		return (Health, Stamina, HungerLevel, Toxicity);
	}

	public override void _Ready()
	{
		node_Timer = new Timer { WaitTime = 1.0 };
		AddChild(node_Timer);

		node_Timer.Timeout += () =>
		{
			if (ToxicityDamage > 0f && Health > MinimumHealthReserved)
				Health = Mathf.Max(MinimumHealthReserved, Health - ToxicityDamage);
		};

		node_Timer.Start();
	}
}
