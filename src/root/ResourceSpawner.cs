using System;
using System.Collections.Generic;
using Godot;

public partial class ResourceSpawner : Node3D
{
	private const int MaxMapX = 20;
	private const int MinMapX = -20;
	private const int MaxMapZ = 20;
	private const int MinMapZ = -20;

	private const string ItemPath = "res://scenes/item.tscn";
	private const string ItemSourcePath = "res://scenes/item_source.tscn";

	[Export] public bool SpawnOnReady = true;

	private PackedScene ItemScene;
	private PackedScene ItemSourceScene;

	private readonly Dictionary<string, int> ItemTable = new()
	{
		{ "pebble", 70 },
		{ "mushroom", 20 },
		{ "fungi", 40 },
	};

	private readonly Dictionary<string, int> ResourceTable = new()
	{
		{ "tree", 50 },
		{ "rock", 50 }
	};

	public override void _Ready()
	{
		ItemScene = GD.Load<PackedScene>(ItemPath);
		ItemSourceScene = GD.Load<PackedScene>(ItemSourcePath);

		if (SpawnOnReady){
			SpawnItems(20);
			SpawnResources(8);
		}
	}

	private string GetRandomEntry(Dictionary<string, int> table)
	{
		int totalWeight = 0;
		foreach (var entry in table)
			totalWeight += Mathf.Max(0, entry.Value);

		if (totalWeight <= 0)
			return string.Empty;

		int randomValue = GD.RandRange(1, totalWeight);

		foreach (var entry in table)
		{
			randomValue -= Mathf.Max(0, entry.Value);

			if (randomValue <= 0)
				return entry.Key;
		}

		return string.Empty;
	}

	private void Spawn(PackedScene scene, int count, Dictionary<string, int> table, string methodName, string warning)
	{
		if (scene == null)
		{
			GD.PushWarning(warning);
			return;
		}

		for (int i = 0; i < count; i++)
		{
			int x = GD.RandRange(MinMapX, MaxMapX);
			int z = GD.RandRange(MinMapZ, MaxMapZ);

			Node3D instance = scene.Instantiate<Node3D>();

			AddChild(instance);
			instance.GlobalPosition = new Vector3(x, 0.5f, z);

			instance.Call(methodName, GetRandomEntry(table));
		}
	}

	public void SpawnItems(int count)
	{
		Spawn(ItemScene, count, ItemTable, "SetItem", "item scene not found");
	}

	public void SpawnResources(int count)
	{
		Spawn(ItemSourceScene, count, ResourceTable, "SetSource", "item_source scene not found");
	}
}
