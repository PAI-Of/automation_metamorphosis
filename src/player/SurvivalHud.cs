using Godot;

public partial class SurvivalHud : Control
{
	[Export] public NodePath SurvivalSystemPath = "../../SurvivalSystem";

	private SurvivalSystem SurvivalSystem;
	private TextureRect HealthImage;

	private Texture2D[] HealthTextures = new Texture2D[5];

	public override void _Ready()
	{
		SurvivalSystem = GetNode<SurvivalSystem>(SurvivalSystemPath);

		HealthImage = GetNode<TextureRect>("Healthbar");

		string[] HealthbarNames = { "lowest", "low", "median", "enough", "full" };

		for (int i = 0; i < HealthbarNames.Length; i++)
			HealthTextures[i] = GD.Load<Texture2D>($"res://assets/interface/healthbar/{HealthbarNames[i]}.png");

		UpdateHealthbar();
	}

	public override void _Process(double delta)
	{
		SurvivalSystem.GiveDamage(10f * (float)delta); // 10 HP per second
		UpdateHealthbar();
	}

	private void UpdateHealthbar()
	{
		float health = Mathf.Clamp(SurvivalSystem.GetHealth(), 0f, 100f);

		HealthImage.Texture = HealthTextures[
			health >= 80f ? 4 :
			health >= 60f ? 3 :
			health >= 40f ? 2 :
			health >= 20f ? 1 : 0
		];
	}
}
