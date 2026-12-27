using Godot;
using System.Text.Json;


public enum ItemOrigin
{
	Natural,
	Dropped
}

public partial class Item : Node3D
{
	private const float RayStartHeight = 50f;
	private const float RayLength = 100f;
	private const int MaxGroundSnapAttempts = 5;

	[Export] public string ItemId { get; set; } = string.Empty;
	[Export] public ItemOrigin Origin { get; set; } = ItemOrigin.Natural;
	[Export] public float RespawnTimeSeconds { get; set; } = 120.0f;


	private Node3D MeshInstance;
	private ItemFormat ItemData;
	private bool PendingGroundSnap;
	private int GroundSnapAttempts;
	public bool IsPickedUp { get; private set; }
	private CollisionShape3D InteractionShape; 
	private float RespawnTimer;

	public override void _Ready()
	{
		SetPhysicsProcess(false);
		SetProcess(false);
		AddToGroup("item");

		InteractionShape = GetNodeOrNull<CollisionShape3D>("Interface/Shape");

		if (!string.IsNullOrEmpty(ItemId) && ItemData == null)
		{
			SetItem(ItemId);
		} else
		{
			ApplyActiveState();
		}
	}

	public override void _Process(double delta)
	{
		if (Origin != ItemOrigin.Natural || !IsPickedUp)
		{
			SetProcess(false);
			return;
		}

		RespawnTimer -= (float)delta;
		if (RespawnTimer <= 0.0f)
		{
			Respawn();
		}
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

	public void SetItem(string itemName, bool snapToGround = true)
	{
		ItemId = itemName;
		ItemData = LoadItemData(itemName, out string meshPath);

		if (MeshInstance != null && IsInstanceValid(MeshInstance))
		{
			MeshInstance.QueueFree();
			MeshInstance = null;
		}

		if (string.IsNullOrEmpty(meshPath))
		{
			PendingGroundSnap = false;
			SetPhysicsProcess(false);
			ApplyActiveState();
			return;
		}

		PackedScene meshScene = GD.Load<PackedScene>(meshPath);
		if (meshScene == null)
		{
			PendingGroundSnap = false;
			SetPhysicsProcess(false);
			ApplyActiveState();
			return;
		}

		MeshInstance = meshScene.Instantiate<Node3D>();
		AddChild(MeshInstance);
		MeshInstance.Position = Vector3.Zero;
		ApplyActiveState();

		if (snapToGround && !SnapToGround())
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

	public ItemFormat GetItem()
	{
		if (ItemData != null)
		{
			return ItemData;
		}

		if (!string.IsNullOrEmpty(ItemId))
		{
			ItemData = LoadItemData(ItemId, out _);
			return ItemData;
		}

		return null;
	}

	public string Pickup()
	{
		if (IsPickedUp)
		{
			return string.Empty;
		}

		IsPickedUp = true;
		string id = ItemData?.Id ?? ItemId;

		if (Origin == ItemOrigin.Dropped)
		{
			QueueFree();
		}else
		{
			RespawnTimer = Mathf.Max(0.0f, RespawnTimeSeconds);
			ApplyActiveState();
			SetProcess(RespawnTimer > 0.0f);
		}

		return id;
	}

	public void Respawn()
	{
		IsPickedUp = false;
		RespawnTimer = 0.0f;
		ApplyActiveState();
		SetProcess(false);
	}

	public float GetRespawnTimer()
	{
		return RespawnTimer;
	}

	public void ApplyOriginState(ItemOrigin origin, bool isPickedUp, float respawnTimer)
	{
		Origin = origin;

		if (origin == ItemOrigin.Natural && isPickedUp)
		{
			float remaining = Mathf.Max(0.0f, respawnTimer);
			if (remaining <= 0.0f && RespawnTimeSeconds > 0.0f)
			{
				Respawn();
				return;
			}

			IsPickedUp = true;
			RespawnTimer = remaining;
			ApplyActiveState();
			SetProcess(RespawnTimer > 0.0f);
			return;
		}

		IsPickedUp = false;
		RespawnTimer = 0.0f;
		ApplyActiveState();
		SetProcess(false);
	}

	public void ApplyActiveState()
	{
		bool active = !IsPickedUp;

		if (MeshInstance != null && IsInstanceValid(MeshInstance))
		{
			MeshInstance.Visible = active;
		}

		if (InteractionShape != null && IsInstanceValid(InteractionShape))
		{
			InteractionShape.SetDeferred(CollisionShape3D.PropertyName.Disabled, !active);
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
		var Exclude = new Godot.Collections.Array<Rid>();

		SceneTree tree = GetTree();
		if (tree != null)
		{
			foreach (Node node in tree.GetNodesInGroup("item_source"))
			{
				if (node is CollisionObject3D body)
				{
					Exclude.Add(body.GetRid());
				}
			}

			foreach (Node node in tree.GetNodesInGroup("player"))
			{
				if (node is CollisionObject3D body)
				{
					Exclude.Add(body.GetRid());
				}
			}
		}

		if (Exclude.Count > 0)
		{
			Query.Exclude = Exclude;
		}

		var Result = World.DirectSpaceState.IntersectRay(Query);

		if (Result.Count > 0)
		{
			HitPos = (Vector3)Result["position"];
			return true;
		}

		return false;
	}

	private ItemFormat LoadItemData(string itemName, out string meshPath)
	{
		meshPath = string.Empty;
		string path = $"res://assets/items/{itemName}.json";
		using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
		if (file == null)
		{
			GD.PushWarning($"Item definition not found: {path}");
			return null;
		}

		string json = file.GetAsText();
		ItemFormat data = JsonSerializer.Deserialize<ItemFormat>(json);
		if (data != null)
		{
			if (string.IsNullOrEmpty(data.Id) || data.Id == "null")
			{
				data.Id = itemName;
			}
			meshPath = data.Mesh ?? string.Empty;
		}
		return data;
	}

	public (Vector3 position, string type) GetItemObject()
	{
		return (GlobalPosition, ItemId);
	}

	public void ApplySpecialData(SpecialItemData data)
	{
		if (data == null)
			return;

		ItemFormat Item = GetItem();
		if (Item == null || !SaveRules.IsSpecialCategory(Item.Category))
			return;

		Item.Durability = data.Durability;
		Item.Effects = data.Effects;
	}
}
