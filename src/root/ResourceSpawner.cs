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
		{ "rock", 50 },
		{ "sugarcane", 30 }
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

	private void Spawn(PackedScene scene, int count, Dictionary<string, int> table, string definitionDir, string warning)
	{
		if (scene == null)
		{
			GD.PushWarning(warning);
			return;
		}

		Dictionary<string, int> validTable = BuildValidTable(table, definitionDir);
		if (validTable.Count == 0)
		{
			return;
		}

		for (int i = 0; i < count; i++)
		{
			string entryId = GetRandomEntry(validTable);
			if (string.IsNullOrEmpty(entryId))
			{
				continue;
			}

			int x = GD.RandRange(MinMapX, MaxMapX);
			int z = GD.RandRange(MinMapZ, MaxMapZ);

			Node3D instance = scene.Instantiate<Node3D>();

			if (instance is Item item)
			{
				item.Origin = ItemOrigin.Natural;
			}

			AddChild(instance);
			instance.GlobalPosition = new Vector3(x, 0.5f, z);

			if (instance is Item spawnedItem)
			{
				spawnedItem.SetItem(entryId);
			}
			else if (instance is ItemSource spawnedSource && !spawnedSource.SetSource(entryId))
			{
				spawnedSource.RemoveFromGroup("item_source");
				spawnedSource.QueueFree();
			}
		}
	}

	private static Dictionary<string, int> BuildValidTable(Dictionary<string, int> table, string definitionDir)
	{
		var valid = new Dictionary<string, int>();
		foreach (var entry in table)
		{
			if (entry.Value <= 0 || string.IsNullOrWhiteSpace(entry.Key))
			{
				continue;
			}

			string path = $"{definitionDir}/{entry.Key}.json";
			if (!FileAccess.FileExists(path))
			{
				GD.PushWarning($"ResourceSpawner: skipping '{entry.Key}' because '{path}' was not found.");
				continue;
			}

			valid[entry.Key] = entry.Value;
		}

		return valid;
	}

	public void SpawnItems(int count)
	{
		Spawn(ItemScene, count, ItemTable, "res://assets/items", "item scene not found");
	}

	public void SpawnResources(int count)
	{
		Spawn(ItemSourceScene, count, ResourceTable, "res://assets/resources", "item_source scene not found");
	}
}
