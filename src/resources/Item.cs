using Godot;
using System.Text.Json;

/*
- GetItem(); (no inputs)
	- returns item metadata (ItemFormat, including Name/Id)
- Pickup(); (no inputs)
	- queue_free() and returns itemId
*/
public partial class Item : Node3D
{
	private const float RayStartHeight = 50f;
	private const float RayLength = 100f;
	private const int MaxGroundSnapAttempts = 5;

	[Export] public string ItemId { get; set; } = string.Empty;

	private Node3D MeshInstance;
	private ItemFormat ItemData;
	private bool PendingGroundSnap;
	private int GroundSnapAttempts;
	private bool IsPickedUp;

	public override void _Ready()
	{
		SetPhysicsProcess(false);
		AddToGroup("item");

		if (!string.IsNullOrEmpty(ItemId) && ItemData == null)
		{
			SetItem(ItemId);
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

	public void SetItem(string itemName)
	{
		ItemId = itemName;
		ItemData = LoadItemData(itemName, out string meshPath);
		if (string.IsNullOrEmpty(meshPath))
		{
			return;
		}

		PackedScene meshScene = GD.Load<PackedScene>(meshPath);
		if (meshScene == null)
		{
			return;
		}

		if (MeshInstance != null && IsInstanceValid(MeshInstance))
		{
			MeshInstance.QueueFree();
		}

		MeshInstance = meshScene.Instantiate<Node3D>();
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
		QueueFree();
		return id;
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
