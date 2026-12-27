using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

public class ResourceDropFormat
{
	[JsonPropertyName("itemid")]
	public string ItemId { get; set; } = string.Empty;

	[JsonPropertyName("chance")]
	public int Chance { get; set; }

	[JsonPropertyName("min")]
	public int Minimum { get; set; }

	[JsonPropertyName("max")]
	public int Maximum {get; set;}
}

public class ResourceSourceFormat
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = string.Empty;

	[JsonPropertyName("verb")]
	public string Verb { get; set; } = "Harvest";

	[JsonPropertyName("model")]
	public string Model { get; set; } = string.Empty;

	[JsonPropertyName("health")]
	public int Health { get; set; } = 100;

	[JsonPropertyName("drops")]
	public List<ResourceDropFormat> Drops { get; set; } = new();

	[JsonPropertyName("weak_tool")]
	public string WeakTool { get; set; } = string.Empty;

	[JsonPropertyName("respawn_time")]
	public int RespawnTime { get; set; } = 60;

	[JsonPropertyName("collision_margin")]
	public float CollisionMargin { get; set; } = 0.1f;

	[JsonPropertyName("collision_type")]
	public string CollisionType { get; set; } = "biggest";
}

public partial class ItemSource : StaticBody3D
{
	private const string ResourceDataDir = "res://assets/resources";
	private const string ItemScenePath = "res://scenes/item.tscn";
	private const float DefaultCollisionMargin = 0.1f;
	private const float HealthLabelPadding = 0.35f;
	private const float DropScatterRadius = 1.0f;
	private const float DropSpawnHeight = 0.5f;
	private const float DistanceCheckInterval = 0.25f;

	[Export] public string SourceId { get; set; } = string.Empty;
	[Export] public float DespawnDistance { get; set; } = 60.0f;

	public int MaxHealth { get; private set; } = 100;
	public int CurrentHealth { get; private set; } = 100;
	public bool IsDepleted { get; private set;}

	public string Verb => SourceData?.Verb ?? "Harvest";
	public string WeakTool => SourceData?.WeakTool ?? string.Empty;
	public string DisplayName => !string.IsNullOrWhiteSpace(SourceData?.Id) ? SourceData.Id : SourceId;

	private ResourceSourceFormat SourceData;
	private CollisionShape3D CollisionShape; 
	private Label3D HealthLabel; 
	private Node3D ModelInstance;
	private PackedScene ItemScene;
	private Node3D PlayerNode;

	private readonly RandomNumberGenerator RNG = new();

	private float RespawnTimer;
	private float DistanceCheckTimer;
	private bool IsCulledByDistance;

	public override void _Ready()
	{
		AddToGroup("item_source");
		RNG.Randomize();
		CollisionShape = GetNodeOrNull<CollisionShape3D>("Shape");
		
		if (CollisionShape == null)
		{
			CollisionShape = new CollisionShape3D { Name = "Shape" }; 
			AddChild(CollisionShape);
		}

		HealthLabel = GetNodeOrNull<Label3D>("Health");
		if (ResourceLoader.Exists(ItemScenePath))
		{
			ItemScene = GD.Load<PackedScene>(ItemScenePath);
		}

		if (!string.IsNullOrWhiteSpace(SourceId))
		{
			SetSource(SourceId);
		} else
		{
			UpdateHealthLabel();
			ApplyActiveState();
		}
	}

	public override void _Process(double delta)
	{
		float deltaTime = (float)delta;

		if (IsDepleted && SourceData != null && SourceData.RespawnTime > 0)
		{
			RespawnTimer -= deltaTime; 
			if (RespawnTimer <= 0.0f)
			{
				Respawn();
			}
		}

		DistanceCheckTimer -= deltaTime;
		if (DistanceCheckTimer <= 0.0f)
		{
			DistanceCheckTimer = DistanceCheckInterval;
			UpdateDistanceVisibility();
		}
	}

	public bool SetSource(string sourceId)
	{
		if (string.IsNullOrWhiteSpace(sourceId))
		{
			GD.PushWarning("ItemSource: sourceId is empty.");
			return false;
		}

		ResourceSourceFormat data = LoadSourceData(sourceId);

		if (data == null)
		{
			return false;
		}

		SourceId = sourceId;
		SourceData = data;
		MaxHealth = Mathf.Max(1, data.Health);
		CurrentHealth = MaxHealth;
		IsDepleted = false;
		RespawnTimer = 0.0f;

		LoadModel(data.Model, data.CollisionMargin, data.CollisionType);
		UpdateHealthLabel();
		ApplyActiveState();
		return true;
	}

	public bool GiveDamage(int damage)
	{
		if (IsDepleted || damage <= 0)
		{
			return false;
		}

		CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
		UpdateHealthLabel();

		if (CurrentHealth <= 0)
		{
			Deplete();
			return true;
		}

		return false;
	}

	public new Vector3 GetPosition()
	{
		return GlobalPosition;
	}

	public void Respawn()
	{
		IsDepleted = false;
		RespawnTimer = 0.0f;
		CurrentHealth = MaxHealth;
		UpdateHealthLabel();
		ApplyActiveState();
	}

	private void Deplete()
	{
		IsDepleted = true;
		RespawnTimer = SourceData != null ? Mathf.Max(0, SourceData.RespawnTime) : 0.0f;
		ApplyActiveState();
		SpawnDrops();
	}

	private void SpawnDrops()
	{
		if (SourceData?.Drops == null || SourceData.Drops.Count == 0 || ItemScene == null)
		{
			return;
		}

		Node spawnParent = GetParent() ?? this;
		foreach (ResourceDropFormat drop in SourceData.Drops)
		{
			if (drop == null || string.IsNullOrWhiteSpace(drop.ItemId) || drop.Chance <= 0)
			{
				continue;
			}

			int roll = RNG.RandiRange(1, 100);
			if (roll > drop.Chance)
			{
				continue;
			}

			int min = Mathf.Max(0, drop.Minimum);
			int max = Mathf.Max(min, drop.Maximum);
			int amount = RNG.RandiRange(min, max);

			for (int i = 0; i < amount; i++)
			{
				Item droppedItem = ItemScene.Instantiate<Item>();

				float offsetX = RNG.RandfRange(-DropScatterRadius, DropScatterRadius);
				float offsetZ = RNG.RandfRange(-DropScatterRadius, DropScatterRadius);
				
				droppedItem.Origin = ItemOrigin.Dropped;
				spawnParent.AddChild(droppedItem);
				droppedItem.GlobalPosition = GlobalPosition + new Vector3(offsetX, DropSpawnHeight, offsetZ);
				droppedItem.SetItem(drop.ItemId);
			}
		}
	}

	private void LoadModel(string modelPath, float collisionMargin, string collisionType)
	{
		if (ModelInstance != null && IsInstanceValid(ModelInstance))
		{
			ModelInstance.QueueFree();
			ModelInstance = null;
		}

		if (string.IsNullOrWhiteSpace(modelPath) || !ResourceLoader.Exists(modelPath))
		{
			GD.PushWarning($"ItemSource: model not found at '{modelPath}'.");
			return;
		}

		PackedScene packedModel = GD.Load<PackedScene>(modelPath);
		if (packedModel == null)
		{
			return;
		}

		ModelInstance = packedModel.Instantiate<Node3D>();
		AddChild(ModelInstance);
		ModelInstance.Position = Vector3.Zero;

		GenerateCollisionFromAabb(ModelInstance, collisionMargin, collisionType);
	}

	private void GenerateCollisionFromAabb(Node3D root, float margin, string collisionType)
	{
		List<Aabb> meshAabbs = new();
		CollectMeshAabbs(root, Transform3D.Identity, meshAabbs);

		if (meshAabbs.Count == 0)
		{
			return;
		}

		Aabb fullAabb = meshAabbs[0];
		for (int i = 1; i < meshAabbs.Count; i++)
		{
			fullAabb = fullAabb.Merge(meshAabbs[i]);
		}

		string normalizedType = collisionType?.Trim().ToLowerInvariant();
		Aabb targetAabb;

		if (normalizedType == "smallest")
		{
			targetAabb = SelectSmallestAabb(meshAabbs, fullAabb);
		}
		else
		{
			if (!string.IsNullOrEmpty(normalizedType) && normalizedType != "biggest")
			{
				GD.PushWarning($"ItemSource: unknown collision_type '{collisionType}' for '{SourceId}', defaulting to 'biggest'.");
			}
			targetAabb = fullAabb;
		}

		float effectiveMargin = margin >= 0.0f ? margin : DefaultCollisionMargin;
		targetAabb = targetAabb.Grow(effectiveMargin);

		CollisionShape.Shape = new BoxShape3D
		{
			Size = targetAabb.Size
		};

		Vector3 collisionCenter = targetAabb.GetCenter();
		CollisionShape.Position = collisionCenter;

		if (HealthLabel != null)
		{
			HealthLabel.Position = new Vector3(collisionCenter.X, fullAabb.End.Y + HealthLabelPadding, collisionCenter.Z);
		}
	}

	private static Aabb SelectSmallestAabb(List<Aabb> meshAabbs, Aabb fullAabb)
	{
		// Prefer meshes grounded near the base of the model so elevated branches/leaves
		// (which can be smaller than the trunk) aren't chosen over the trunk.
		float groundTolerance = Mathf.Max(0.25f, fullAabb.Size.Y * 0.1f);
		float maxBaseY = fullAabb.Position.Y + groundTolerance;

		bool found = false;
		Aabb bestAabb = meshAabbs[0];
		float bestFootprint = float.MaxValue;
		float bestVolume = float.MaxValue;

		foreach (Aabb aabb in meshAabbs)
		{
			if (aabb.Position.Y > maxBaseY)
			{
				continue;
			}

			float footprint = aabb.Size.X * aabb.Size.Z;
			float volume = footprint * aabb.Size.Y;

			if (!found || footprint < bestFootprint || (Mathf.IsEqualApprox(footprint, bestFootprint) && volume < bestVolume))
			{
				found = true;
				bestAabb = aabb;
				bestFootprint = footprint;
				bestVolume = volume;
			}
		}

		return bestAabb;
	}

	private static void CollectMeshAabbs(Node node, Transform3D parentTransform, List<Aabb> meshAabbs)
	{
		Transform3D currentTransform = parentTransform;
		if (node is Node3D node3D)
		{
			currentTransform = parentTransform * node3D.Transform;
		}

		if (node is MeshInstance3D meshInstance && meshInstance.Mesh != null)
		{
			meshAabbs.Add(currentTransform * meshInstance.GetAabb());
		}

		foreach (Node child in node.GetChildren())
		{
			CollectMeshAabbs(child, currentTransform, meshAabbs);
		}
	}

	private void UpdateDistanceVisibility()
	{
		if (PlayerNode == null || !IsInstanceValid(PlayerNode))
		{
			PlayerNode = GetTree().GetFirstNodeInGroup("player") as Node3D;
		}

		if (PlayerNode == null)
		{
			return;
		}

		float maxDistSq = DespawnDistance * DespawnDistance;
		bool tooFar = GlobalPosition.DistanceSquaredTo(PlayerNode.GlobalPosition) > maxDistSq;
		if (tooFar != IsCulledByDistance)
		{
			IsCulledByDistance = tooFar;
			ApplyActiveState();
		}
	}

	private void ApplyActiveState()
	{
		bool active = !IsDepleted && !IsCulledByDistance;

		if (ModelInstance != null && IsInstanceValid(ModelInstance))
		{
			ModelInstance.Visible = active;
		}

		if (HealthLabel != null)
		{
			HealthLabel.Visible = active;
		}

		if (CollisionShape != null)
		{
			CollisionShape.SetDeferred(CollisionShape3D.PropertyName.Disabled, !active);
		}
	}

	private void UpdateHealthLabel()
	{
		if (HealthLabel != null)
		{
			HealthLabel.Text = $"{CurrentHealth}/{MaxHealth}";
		}
	}

	private static ResourceSourceFormat LoadSourceData(string sourceId)
	{
		string path = $"{ResourceDataDir}/{sourceId}.json";
		if (!FileAccess.FileExists(path))
		{
			GD.PushWarning($"ItemSource: definition not found at '{path}'.");
			return null;
		}

		using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
		if (file == null)
		{
			return null;
		}

		try
		{
			ResourceSourceFormat data = JsonSerializer.Deserialize<ResourceSourceFormat>(file.GetAsText());

			if (data != null && string.IsNullOrWhiteSpace(data.Id))
			{
				data.Id = sourceId;
			}
			return data;
		} catch (JsonException ex)
		{
			GD.PushWarning($"ItemSource: invalid JSON in '{path}': {ex.Message}");
			return null;
		}
	}

	public (Vector3 position, string sourceId) GetItemSourceObject()
	{
		return (GlobalPosition, SourceData?.Id ?? SourceId);
	}

	public float GetRespawnTimer()
	{
		return RespawnTimer;
	}

	public void ApplyState(int currentHealth, bool isDepleted, float respawnTimer)
	{
		if (isDepleted && SourceData != null && SourceData.RespawnTime > 0 && respawnTimer <= 0.0f)
		{
			Respawn();
			return;
		}

		CurrentHealth = Mathf.Clamp(currentHealth, 0, MaxHealth);
		IsDepleted = isDepleted;
		RespawnTimer = Mathf.Max(0.0f, respawnTimer);
		UpdateHealthLabel();
		ApplyActiveState();
	}
}
