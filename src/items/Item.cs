using Godot;
using System.Text.Json.Nodes;

public partial class Item : Node3D
{
	private const float RayStartHeight = 50f;
	private const float RayLength = 100f;
	private const int MaxGroundSnapAttempts = 5;

	private Node3D MeshInstance;
	private bool PendingGroundSnap;
	private int GroundSnapAttempts;

	public override void _Ready()
	{
		SetPhysicsProcess(false);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!PendingGroundSnap)
		{
			SetPhysicsProcess(false);
			return;
		}

		GroundSnapAttempts++;
		if (SnapToGround() || GroundSnapAttempts >= MaxGroundSnapAttempts)
		{
			PendingGroundSnap = false;
			SetPhysicsProcess(false);
		}
	}

	public void SetItem(string ItemName)
	{
		string MeshPath = ReadItem(ItemName)[0];
		if (string.IsNullOrEmpty(MeshPath))
		{
			return;
		}

		PackedScene MeshScene = GD.Load<PackedScene>(MeshPath);
		if (MeshScene == null)
		{
			return;
		}

		if (MeshInstance != null && IsInstanceValid(MeshInstance))
		{
			MeshInstance.QueueFree();
		}

		MeshInstance = MeshScene.Instantiate<Node3D>();
		AddChild(MeshInstance);
		MeshInstance.Position = Vector3.Zero;

		if (!SnapToGround())
		{
			PendingGroundSnap = true;
			GroundSnapAttempts = 0;
			SetPhysicsProcess(true);
		}
		else
		{
			PendingGroundSnap = false;
			SetPhysicsProcess(false);
		}
	}

	private bool SnapToGround()
	{
		if (TryGetGroundHit(RayStartHeight, RayLength, out Vector3 HitPos))
		{
			GlobalPosition = HitPos;
			if (MeshInstance != null && IsInstanceValid(MeshInstance))
			{
				MeshInstance.Position = Vector3.Zero;
			}
			return true;
		}

		return false;
	}

	private bool TryGetGroundHit(float RayStartHeight, float RayLength, out Vector3 HitPos)
	{
		HitPos = GlobalPosition;

		World3D World = GetWorld3D();
		if (World == null)
		{
			return false;
		}

		Vector3 From = new Vector3(GlobalPosition.X, GlobalPosition.Y + RayStartHeight, GlobalPosition.Z);
		Vector3 To = new Vector3(From.X, From.Y - RayLength, From.Z);

		var Query = PhysicsRayQueryParameters3D.Create(From, To);
		var Result = World.DirectSpaceState.IntersectRay(Query);

		if (Result.Count > 0)
		{
			HitPos = (Vector3)Result["position"];
			return true;
		}

		return false;
	}

	public string[] ReadItem(string ItemName)
	{
		string Path = $"res://assets/items/{ItemName}.json";
		using var File = FileAccess.Open(Path, FileAccess.ModeFlags.Read);
		if (File == null)
		{
			GD.PushWarning($"Item definition not found: {Path}");
			return [string.Empty];
		}

		JsonNode Data = JsonNode.Parse(File.GetAsText());
		string Mesh = (string)Data?["mesh"] ?? string.Empty;

		// for now just read and return mesh
		return [Mesh];
	}
}
