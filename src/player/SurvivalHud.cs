using Godot;

public partial class SurvivalHud : Control
{
	[Export] public NodePath SurvivalSystemPath = "../../SurvivalSystem";

	private SurvivalSystem SurvivalSystem;
	private TextureRect HealthImage;
	private TextureProgressBar StaminaBar;
	private TextureProgressBar HungerBar;
	private TextureRect ToxicityImage;

	private Texture2D[] HealthTextures = new Texture2D[5];
	private Texture2D[] ToxicityTextures = new Texture2D[5];

	public override void _Ready()
	{
		SurvivalSystem = GetNode<SurvivalSystem>(SurvivalSystemPath);

		HealthImage = GetNode<TextureRect>("Healthbar");
		StaminaBar = GetNode<TextureProgressBar>("Stamina");
		HungerBar = GetNode<TextureProgressBar>("Hunger");
		ToxicityImage = GetNode<TextureRect>("Toxicity");

		string[] HealthbarNames = { "lowest", "low", "median", "enough", "full" };
		string[] ToxicityNames = { "none", "little", "unsafe", "toxic", "deathcall" };

		for (int i = 0; i < HealthbarNames.Length; i++)
			HealthTextures[i] = GD.Load<Texture2D>($"res://assets/interface/healthbar/{HealthbarNames[i]}.png");

		for (int i = 0; i < ToxicityNames.Length; i++)
			ToxicityTextures[i] = GD.Load<Texture2D>($"res://assets/interface/toxicity/{ToxicityNames[i]}.png");

		UpdateInterface();
	}

	// private float ToxicityTimer = 0f;
	public override void _Process(double delta)
	{
		// SurvivalSystem.GiveDamage(10f * (float)delta);
		// ToxicityTimer += (float)delta;
		// if (ToxicityTimer >= 1f)
		// {
		// 	SurvivalSystem.GiveToxicity(1);
		// 	SurvivalSystem.TMP_REM_STAM(1);
		// 	ToxicityTimer -= 1f;
		// }
		SurvivalSystem.PlayerDied += DeathScreen;
		
		UpdateInterface();
	}

	public void DeathScreen()
	{
		// visible / unvisible
	}

	private void UpdateInterface()
	{
		float health = Mathf.Clamp(SurvivalSystem.GetHealth(), 0f, 100f);
		float stamina = Mathf.Clamp(SurvivalSystem.GetStamina(), 0, 100);
		float hunger = Mathf.Clamp(SurvivalSystem.GetHungerLevel(), 0f, 100f);
		int toxicity = SurvivalSystem.GetToxicity();

		HealthImage.Texture = HealthTextures[
			health >= 80f ? 4 :
			health >= 60f ? 3 :
			health >= 40f ? 2 :
			health >= 20f ? 1 : 0
		];

		StaminaBar.Value = stamina;
		HungerBar.Value = hunger;

		ToxicityImage.Texture = ToxicityTextures[
			Mathf.Clamp(toxicity, 0, 4)
		];
	}
}
