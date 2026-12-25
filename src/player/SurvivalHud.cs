using Godot;

public partial class SurvivalHud : Control
{
	[Signal]
	public delegate void RespawnRequestedEventHandler();

	[Export] public NodePath SurvivalSystemPath = "../../SurvivalSystem";

	public NodePath DeathScreenPath = "./DeathScreen";
	public NodePath ToxicityVignette = "./ToxicityVignette";

	private SurvivalSystem SurvivalSystem;
	private TextureRect HealthImage;
	private TextureProgressBar StaminaBar;
	private TextureProgressBar HungerBar;
	private TextureRect ToxicityImage;
	private ColorRect Vignette;
	private Control DeathScreenControl;
	private Label ReasonLabel;
	private Button RespawnButton;

	private Texture2D[] HealthTextures = new Texture2D[5];
	private Texture2D[] ToxicityTextures = new Texture2D[5];

	public override void _Ready()
	{
		SurvivalSystem = GetNode<SurvivalSystem>(SurvivalSystemPath);

		HealthImage = GetNode<TextureRect>("Healthbar");
		StaminaBar = GetNode<TextureProgressBar>("Stamina");
		HungerBar = GetNode<TextureProgressBar>("Hunger");
		ToxicityImage = GetNode<TextureRect>("Toxicity");
		Vignette = GetNode<ColorRect>(ToxicityVignette);
		DeathScreenControl = GetNode<Control>(DeathScreenPath);
		ReasonLabel = GetNodeOrNull<Label>("DeathScreen/Reason");
		RespawnButton = GetNodeOrNull<Button>("DeathScreen/RespawnButton");

		DeathScreenControl.Visible = false;

		SurvivalSystem.PlayerDied += DeathScreen;
		if (RespawnButton != null)
		{
			RespawnButton.Pressed += OnRespawnPressed;
		}

		string[] HealthbarNames = { "lowest", "low", "median", "enough", "full" };
		string[] ToxicityNames = { "none", "little", "unsafe", "toxic", "deathcall" };

		for (int i = 0; i < HealthbarNames.Length; i++)
			HealthTextures[i] = GD.Load<Texture2D>($"res://assets/interface/healthbar/{HealthbarNames[i]}.png");

		for (int i = 0; i < ToxicityNames.Length; i++)
			ToxicityTextures[i] = GD.Load<Texture2D>($"res://assets/interface/toxicity/{ToxicityNames[i]}.png");

		UpdateInterface();
	}

	public override void _ExitTree()
	{
		if (SurvivalSystem != null && IsInstanceValid(SurvivalSystem))
			SurvivalSystem.PlayerDied -= DeathScreen;

		if (RespawnButton != null && IsInstanceValid(RespawnButton))
			RespawnButton.Pressed -= OnRespawnPressed;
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

		if (DeathScreenControl.Visible)
			return;

		Vignette.Visible = SurvivalSystem.GetToxicity() >= 3;
		UpdateInterface();
	}

	public void DeathScreen(string reason)
	{
		HealthImage.Visible = false;
		StaminaBar.Visible = false;
		HungerBar.Visible = false;
		ToxicityImage.Visible = false;
		Vignette.Visible = false;
		if (ReasonLabel != null)
		{
			ReasonLabel.Text = reason;
		}
		DeathScreenControl.Visible = true;
	}

	public void ResetHud()
	{
		DeathScreenControl.Visible = false;
		HealthImage.Visible = true;
		StaminaBar.Visible = true;
		HungerBar.Visible = true;
		ToxicityImage.Visible = true;
		Vignette.Visible = SurvivalSystem.GetToxicity() >= 3;
		UpdateInterface();
	}

	private void OnRespawnPressed()
	{
		EmitSignal(SignalName.RespawnRequested);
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
