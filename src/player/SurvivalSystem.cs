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

    public void GiveToxicity(int level)
    {
        Toxicity = Mathf.Clamp(level, 0, 4);

        switch (Toxicity)
        {
            case 1:
                ToxicityDamage = 0.1f;
                MinimumHealthReserved = 30f;
                break;
            case 2:
                ToxicityDamage = 0.2f;
                MinimumHealthReserved = 15f;
                break;
            case 3:
                ToxicityDamage = 0.4f;
                MinimumHealthReserved = 5f;
                break;
            case 4:
                ToxicityDamage = 0.8f;
                MinimumHealthReserved = 0f;
                break;
            default:
                ToxicityDamage = 0f;
                MinimumHealthReserved = 1f;
                break;
        }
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
