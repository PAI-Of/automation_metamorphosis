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

	private Node3D Head;
	private CollisionShape3D Shape;
	private CollisionShape3D CrouchShape;
	private InventoryUI InventoryOverlay;

	private SurvivalSystem SurvivalSystem;

	private float Pitch = 0.0f;
	private bool IsCrouching = false; 
	private float CurrentHeadY;

	public override void _Ready()
	{
		Head = GetNode<Node3D>("Head");
		Shape = GetNode<CollisionShape3D>("Standing");
		CrouchShape = GetNode<CollisionShape3D>("Crouching");
		InventoryOverlay = GetNodeOrNull<InventoryUI>("InventoryOverlay");
		SurvivalSystem = GetNode<SurvivalSystem>("SurvivalSystem");

		CurrentHeadY = CAM_Y; // stand
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	/* Handles captured mouse look input for camera yaw and pitch rotation. */
	public override void _Input(InputEvent Event)
	{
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

	public override void _PhysicsProcess(double delta)
	{
		float deltaTime = (float)delta;
		Vector3 velocity = Velocity;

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

		if (!IsOnFloor())
			velocity.Y -= (9.8f * 2) * deltaTime;

		if (canMove && Input.IsActionJustPressed("jump") && IsOnFloor() && !IsCrouching)
		{
			SurvivalSystem.PerformedAction(SurvivalSystem.ACTION.Jump, (float)delta);
			velocity.Y = JUMP_VELOCITY;
		}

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
				SurvivalSystem.GiveDamage(5.0f * (float)delta);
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

		Velocity = velocity; 
		MoveAndSlide();
	}
}
