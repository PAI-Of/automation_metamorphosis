using Godot; 

public partial class Player : CharacterBody3D
{
	[Export] public float WALK_SPEED = 5.0f;
	[Export] public float SPRINT_SPEED = 8.0f;
	[Export] public float CROUCH_SPEED = 2.5f;
	[Export] public float JUMP_VELOCITY = 4.5f;
	[Export] public float MOUSE_SENSITIVITY = 0.003f;
	
	[Export] public float CAM_Y = 0.8f;
	[Export] public float CAM_CY = 0.3f;

	public float DIZ_COOLDOWN = 0.5f;
	public float DIZ_DURATION = 0.25f;
	public float[] DIZ_DIS = [0.1f, 0.2f, 0.3f];

	private Node3D Head;
	private CollisionShape3D Shape;
	private CollisionShape3D CrouchShape;
	private InventoryUI InventoryOverlay;
	private HotbarUI Hotbar;
	private SurvivalHud SurvivalHud;
	private Label InteractionPrompt;
	private Node InteractionNode;

	private SurvivalSystem SurvivalSystem;

	private readonly RandomNumberGenerator RNG = new();

	private float Pitch = 0.0f;
	private bool IsCrouching = false;
	private bool IsDead = false;
	private float CurrentHeadY;

	private float DistractionCooldown = 0.0f;
	private Vector3 DistractionTotal = Vector3.Zero;
	private Vector3 DistractionApplied = Vector3.Zero;
	private float DistractionTimer = 0.0f;
	public override void _Ready()
	{
		Head = GetNode<Node3D>("Head");
		Shape = GetNode<CollisionShape3D>("Standing");
		CrouchShape = GetNode<CollisionShape3D>("Crouching");
		InventoryOverlay = GetNodeOrNull<InventoryUI>("HUD/InventoryOverlay");
		Hotbar = GetNodeOrNull<HotbarUI>("HUD/HotbarUI");
		SurvivalHud = GetNodeOrNull<SurvivalHud>("HUD/SurvivalHUD");
		InteractionPrompt = GetNodeOrNull<Label>("HUD/InteractionPrompt");
		InteractionNode = GetNodeOrNull<Node>("Interaction");
		SurvivalSystem = GetNode<SurvivalSystem>("SurvivalSystem");

		SurvivalSystem.PlayerDied += OnPlayerDied;
		if (SurvivalHud != null)
		{
			SurvivalHud.RespawnRequested += Respawn;
		}

		RNG.Randomize();

		CurrentHeadY = CAM_Y; // stand
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	public override void _ExitTree()
	{
		if (SurvivalSystem != null && IsInstanceValid(SurvivalSystem))
			SurvivalSystem.PlayerDied -= OnPlayerDied;

		if (SurvivalHud != null && IsInstanceValid(SurvivalHud))
			SurvivalHud.RespawnRequested -= Respawn;
	}

	private void OnPlayerDied(string reason)
	{
		IsDead = true;
		Velocity = Vector3.Zero;
		DistractionTotal = Vector3.Zero;
		DistractionApplied = Vector3.Zero;
		DistractionTimer = 0.0f;
		DistractionCooldown = 0.0f;

		if (InventoryOverlay != null)
		{
			InventoryOverlay.Visible = false;
			InventoryOverlay.ProcessMode = ProcessModeEnum.Disabled;
		}

		if (Hotbar != null)
		{
			Hotbar.Visible = false;
			Hotbar.ProcessMode = ProcessModeEnum.Disabled;
		}

		if (InteractionPrompt != null)
		{
			InteractionPrompt.Visible = false;
		}

		if (InteractionNode != null)
		{
			InteractionNode.ProcessMode = ProcessModeEnum.Disabled;
		}

		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	public void Respawn()
	{
		IsDead = false;
		SurvivalSystem.Reset();

		GlobalPosition = new Vector3(0.0f, 1.0f, 0.0f);
		Velocity = Vector3.Zero;
		Rotation = Vector3.Zero;
		Pitch = 0.0f;
		Head.Rotation = Vector3.Zero;
		IsCrouching = false;
		CurrentHeadY = CAM_Y;
		Shape.Disabled = false;
		CrouchShape.Disabled = true;

		if (InventoryOverlay != null)
		{
			InventoryOverlay.ProcessMode = ProcessModeEnum.Inherit;
			InventoryOverlay.Visible = false;
		}

		if (Hotbar != null)
		{
			Hotbar.ProcessMode = ProcessModeEnum.Inherit;
		}

		if (InteractionNode != null)
		{
			InteractionNode.ProcessMode = ProcessModeEnum.Inherit;
		}

		SurvivalHud?.ResetHud();
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	/* Handles captured mouse look input for camera yaw and pitch rotation. */
	public override void _Input(InputEvent Event)
	{
		if (IsDead)
			return;

		/* Apply camera rotation only when mouse movement occurs while the cursor is captured. */
		if (Event is InputEventMouseMotion Motion && Input.MouseMode == Input.MouseModeEnum.Captured)
		{
			RotateY(-Motion.Relative.X * MOUSE_SENSITIVITY);
			Pitch = Mathf.Clamp(Pitch - Motion.Relative.Y * MOUSE_SENSITIVITY, -1.5f, 1.5f);
			Head.Rotation = new Vector3(Pitch, 0, 0);
		}
	}

	/* Toggles mouse capture on pause only when no active UI overlay has already consumed the ESC key. */
	public override void _UnhandledInput(InputEvent Event)
	{
		if (IsDead)
			return;

		/* Switch between captured and visible mouse mode when pause is pressed without an open overlay. */
		if (Event.IsActionPressed("pause"))
		{
			/* Release the mouse if currently captured, otherwise recapture it. */
			if (Input.MouseMode == Input.MouseModeEnum.Captured)
			{
				Input.MouseMode = Input.MouseModeEnum.Visible;
			}
			else
			{
				Input.MouseMode = Input.MouseModeEnum.Captured;
			}
		}
	}

	private Vector3 GetMovementDistraction(Vector2 InputDirection)
	{
		if (DistractionCooldown > 0.0f)
			return Vector3.Zero;

		DistractionCooldown = DIZ_COOLDOWN;

		if (RNG.Randf() > 0.3f)
			return Vector3.Zero;

		Vector2[] Directions =
		{
			Vector2.Left,
			Vector2.Right,
			Vector2.Up,
			Vector2.Down
		};

		Vector2 DistractionDirection;

		do
		{
			DistractionDirection = Directions[RNG.RandiRange(0, Directions.Length - 1)];
		} while (DistractionDirection == InputDirection);

		float Roll = RNG.Randf();
		float Distance;

		if (Roll < 0.6f)
		{
			Distance = DIZ_DIS[0];
		} else if (Roll < 0.9f)
		{
			Distance = DIZ_DIS[1];
		} else
		{
			Distance = DIZ_DIS[2];
		}

		Vector3 WorldDirection = (
			Transform.Basis * new Vector3(
				DistractionDirection.X, 0,
				DistractionDirection.Y
			)
		).Normalized();

		return WorldDirection * Distance;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (IsDead)
			return;

		float deltaTime = (float)delta;
		Vector3 velocity = Velocity;

		bool isDistracting = DistractionTotal != Vector3.Zero;
		if (!isDistracting)
		{
			DistractionCooldown = Mathf.Max(0.0f, DistractionCooldown - deltaTime);
		}

		bool canMove = (InventoryOverlay == null || !InventoryOverlay.Visible) && Input.MouseMode == Input.MouseModeEnum.Captured;
		bool wantCrouch = canMove ? Input.IsActionPressed("crouch") : IsCrouching;

		IsCrouching = wantCrouch;

		if (IsCrouching)
		{
			Shape.Disabled = true;
			CrouchShape.Disabled = false;
			CurrentHeadY = Mathf.Lerp(CurrentHeadY, CAM_CY, CROUCH_SPEED * deltaTime);
		} else 
		{
			Shape.Disabled = false; 
			CrouchShape.Disabled = true; 
			CurrentHeadY = Mathf.Lerp(CurrentHeadY, CAM_Y, CROUCH_SPEED * deltaTime);
		}

		Vector3 headPosition = Head.Position; 
		headPosition.Y = CurrentHeadY; 
		Head.Position = headPosition; 

		// Gravity
		if (!IsOnFloor())
			velocity.Y -= (9.8f * 2) * deltaTime;

		// Jumping
		if (canMove && Input.IsActionJustPressed("jump") && IsOnFloor() && !IsCrouching)
		{
			SurvivalSystem.PerformedAction(SurvivalSystem.ACTION.Jump, (float)delta);
			velocity.Y = JUMP_VELOCITY;
		}

		// Movement 
		Vector2 InputDirection = canMove
			? Input.GetVector("move_left", "move_right", "move_forward", "move_backward")
			: Vector2.Zero;
		Vector3 Direction = (Transform.Basis * new Vector3(InputDirection.X, 0, InputDirection.Y)).Normalized();

		float currentSpeed = WALK_SPEED; 

		if (IsCrouching)
		{
			currentSpeed = CROUCH_SPEED;
		}
		else if (canMove && Input.IsActionPressed("sprint") && Direction != Vector3.Zero)
		{
			SurvivalSystem.PerformedAction(SurvivalSystem.ACTION.Sprint, (float)delta);
			if (SurvivalSystem.GetStamina() > 20.0f){
				currentSpeed = SPRINT_SPEED;
			} else
			{
				currentSpeed = SPRINT_SPEED / 2;
			}

			if (SurvivalSystem.GetStamina() == 0)
			{
				SurvivalSystem.GiveDamage(5.0f * (float)delta, "Died due to Cramps");
			}
		}
		else
		{
			SurvivalSystem.RestoreStamina((float)delta);
		}

		if (Direction != Vector3.Zero)
		{
			velocity.X = Direction.X * currentSpeed; 
			velocity.Z = Direction.Z * currentSpeed; 
		}
		else 
		{
			velocity.X = Mathf.MoveToward(velocity.X, 0, currentSpeed * 10 * deltaTime);
			velocity.Z = Mathf.MoveToward(velocity.Z, 0, currentSpeed * 10 * deltaTime);
		}

		Vector3 distraction = Vector3.Zero;
		if (canMove && deltaTime > 0.0f)
		{
			if (!isDistracting && SurvivalSystem.GetToxicity() >= 2 && InputDirection != Vector2.Zero)
			{
				Vector3 newDistraction = GetMovementDistraction(InputDirection);
				if (newDistraction != Vector3.Zero)
				{
					DistractionTotal = newDistraction;
					DistractionApplied = Vector3.Zero;
					DistractionTimer = 0.0f;
					isDistracting = true;
				}
			}

			if (isDistracting)
			{
				DistractionTimer += deltaTime;
				float t = DIZ_DURATION > 0.0f
					? Mathf.Clamp(DistractionTimer / DIZ_DURATION, 0.0f, 1.0f)
					: 1.0f;
				float easedT = Mathf.SmoothStep(0.0f, 1.0f, t);

				Vector3 nextOffset = Vector3.Zero.Lerp(DistractionTotal, easedT);
				distraction = nextOffset - DistractionApplied;
				DistractionApplied = nextOffset;

				if (t >= 1.0f)
				{
					DistractionTotal = Vector3.Zero;
					DistractionApplied = Vector3.Zero;
					DistractionTimer = 0.0f;
				}
			}
		}

		Vector3 baseVelocity = velocity;
		if (distraction != Vector3.Zero)
		{
			velocity.X += distraction.X / deltaTime;
			velocity.Z += distraction.Z / deltaTime;
		}

		Velocity = velocity; 
		MoveAndSlide();

		if (distraction != Vector3.Zero)
		{
			Velocity = new Vector3(baseVelocity.X, Velocity.Y, baseVelocity.Z);
		}
	}
}
