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

	private float Pitch = 0.0f;
	private bool IsCrouching = false; 
	private float CurrentHeadY;

	public override void _Ready()
	{
		Head = GetNode<Node3D>("Head");
		Shape = GetNode<CollisionShape3D>("Standing");
		CrouchShape = GetNode<CollisionShape3D>("Crouching");

		CurrentHeadY = CAM_Y; // stand
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
		{
			RotateY(-motion.Relative.X * MOUSE_SENSITIVITY);
			Pitch = Mathf.Clamp(Pitch - motion.Relative.Y * MOUSE_SENSITIVITY, -1.5f, 1.5f);
			Head.Rotation = new Vector3(Pitch, 0, 0);
		}

		if (@event.IsActionPressed("pause"))
		{
			if (Input.MouseMode == Input.MouseModeEnum.Captured){
				Input.MouseMode = Input.MouseModeEnum.Visible;
			} else {
				Input.MouseMode = Input.MouseModeEnum.Captured;
			}
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		float deltaTime = (float)delta;
		Vector3 velocity = Velocity;

		bool wantCrouch = Input.IsActionPressed("crouch");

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

		if (Input.IsActionJustPressed("jump") && IsOnFloor() && !IsCrouching)
			velocity.Y = JUMP_VELOCITY;

		Vector2 InputDirection = Input.GetVector("move_left", "move_right", "move_forward", "move_backward");
		Vector3 Direction = (Transform.Basis * new Vector3(InputDirection.X, 0, InputDirection.Y)).Normalized();

		float currentSpeed = WALK_SPEED; 
		if (IsCrouching)
			currentSpeed = CROUCH_SPEED;
		else if (Input.IsActionPressed("sprint") && !IsCrouching)
			currentSpeed = SPRINT_SPEED;
		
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
