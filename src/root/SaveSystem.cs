using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

public partial class SaveSystem : Node
{
	private const string SaveRootDir = "user://saves";
	private const string ItemScenePath = "res://scenes/item.tscn";
	private const string ItemSourceScenePath = "res://scenes/item_source.tscn";
	private static readonly JsonSerializerOptions JsonOptions = new(){
		WriteIndented = true
	};

	public static string PendingWorldName { get; set; }

	[Export] public string WorldName = "default";
	[Export] public float AutoSaveIntervalSeconds = 10.0f; // made for debug purposes

	private Timer AutoSaveTimer;

	public override void _Ready()
	{
		if (!string.IsNullOrWhiteSpace(PendingWorldName))
		{
			WorldName = PendingWorldName.Trim();
			PendingWorldName = null;
		}

		Callable.From(InitializeWorld).CallDeferred();

		if (AutoSaveIntervalSeconds > 0.0f)
		{
			AutoSaveTimer = new Timer
			{
				Name = "AutoSaveTimer",
				WaitTime = AutoSaveIntervalSeconds,
				OneShot = false,
				Autostart = true
			};
			AutoSaveTimer.Timeout += OnAutoSaveTimeout;
			AddChild(AutoSaveTimer);
		}
	}

	private void InitializeWorld()
	{
		string metaAbsPath = ProjectSettings.GlobalizePath($"{GetWorldDir(WorldName)}/world.json");
		if (File.Exists(metaAbsPath))
		{
			LoadWorld(WorldName);
		}
		else
		{
			SaveWorld(WorldName);
		}
	}

	public override void _ExitTree()
	{
		if (AutoSaveTimer != null && IsInstanceValid(AutoSaveTimer))
		{
			AutoSaveTimer.Timeout -= OnAutoSaveTimeout;
		}
	}

	private void OnAutoSaveTimeout()
	{
		SaveWorld();
	}

	public void SaveWorld(string worldName = null)
	{
		string targetName = string.IsNullOrWhiteSpace(worldName) ? WorldName : worldName.Trim();
		string worldDir = GetWorldDir(targetName);

		WriteJsonAtomic($"{worldDir}/world.json", new WorldMetaData
		{
			Name = targetName, 
			Version = SaveRules.WorldVersion
		});

		WriteJsonAtomic($"{worldDir}/resources/items.json", CollectWorldItems());
		WriteJsonAtomic($"{worldDir}/resources/sources.json", CollectItemSources());

		Node3D player = GetTree().GetFirstNodeInGroup("player") as Node3D; 

		if (player != null)
		{
			WriteJsonAtomic($"{worldDir}/player/stats.json", CollectPlayerStats(player));
			Inventory inventory = player.GetNodeOrNull<Inventory>("Inventory");

			if (inventory != null)
			{
				WriteJsonAtomic($"{worldDir}/player/inventory.json", CollectInventory(inventory));
			}
		} else
		{
			GD.PushWarning("World save: No node found in player group");
		}
		GD.Print($"World Saved");
	}

	private static void WriteJsonAtomic<T>(string userPath, T data)
	{
		string absPath = ProjectSettings.GlobalizePath(userPath);
		string absDir = Path.GetDirectoryName(absPath);
		if (!string.IsNullOrEmpty(absDir))
			Directory.CreateDirectory(absDir);

		string absTemp = absPath + ".tmp";
		File.WriteAllText(absTemp, JsonSerializer.Serialize(data, JsonOptions));
		if (File.Exists(absPath))
			File.Replace(absTemp, absPath, absPath + ".bak");
		else 
			File.Move(absTemp, absPath);
	}

	public static string GetWorldDir(string worldName)
	{
		string safe = string.IsNullOrWhiteSpace(worldName) ? "default" : string.Join("_", worldName.Trim().Split(Path.GetInvalidFileNameChars()));
		return $"{SaveRootDir}/{safe}";
	}

	private WorldItemsFileData CollectWorldItems()
	{
		var file = new WorldItemsFileData();

		foreach (Node node in GetTree().GetNodesInGroup("item"))
		{
			if (node is not Item item || item.IsQueuedForDeletion())
				continue;

			// Dropped items that were already picked up are about to be freed; don't re-save them.
			if (item.IsPickedUp && item.Origin == ItemOrigin.Dropped)
				continue;

			(Vector3 position, string type) = item.GetItemObject();
			if (string.IsNullOrWhiteSpace(type))
				continue;

			string origin = SaveRules.OriginToString(item.Origin);
			bool isPickedUp = item.Origin == ItemOrigin.Natural && item.IsPickedUp;
			float respawnTimer = isPickedUp ? item.GetRespawnTimer() : 0.0f;

			ItemFormat def = item.GetItem();
			if (def != null && SaveRules.IsSpecialCategory(def.Category))
			{
				file.SpecialItems.Add(new SpecialItemEntryData
				{
					Id = type,
					Position = SaveRules.ToPosArray(position),
					Origin = origin,
					IsPickedUp = isPickedUp,
					RespawnTimer = respawnTimer,
					Data = new SpecialItemData
					{
						Durability = def.Durability,
						Effects = def.Effects
					}
				});
			}
			else
			{
				file.Items.Add(new ItemEntryData
				{
					Id = type,
					Position = SaveRules.ToPosArray(position),
					Origin = origin,
					IsPickedUp = isPickedUp,
					RespawnTimer = respawnTimer
				});
			}
		}

		return file;
	}

	private static InventoryFileData CollectInventory(Inventory inventory){
		var file = new InventoryFileData
		{
			SelectedHotbarIndex = inventory.SelectedHotbarIndex
		};

		InventorySlot[] main = inventory.GetInventory();

		foreach (InventorySlot slot in main)
		{
			if (slot != null && !slot.IsEmpty)
				file.MainSlots.Add(ToSlotSaveData(slot));
		}

		for (int i = 0; i < Inventory.HotbarSlotCount; i++)
		{
			InventorySlot slot = inventory.GetHotbarItem(i);
			if (slot != null && !slot.IsEmpty)
				file.HotbarSlots.Add(ToSlotSaveData(slot));
		}
		string[] ArmorSlotNames = ["helmet", "chestplate", "leggings", "boots"];

		foreach (string slotName in ArmorSlotNames)
		{
			InventorySlot slot = inventory.GetArmorSlot(slotName);

			if (slot != null && !slot.IsEmpty)
				file.ArmorSlots[slotName] = ToSlotSaveData(slot);
		}

		return file;
	}

	private static InventorySlotSaveData ToSlotSaveData(InventorySlot slot)
	{
		var entry = new InventorySlotSaveData
		{
			Slot = slot.Slot,
			Id = slot.Item.Id,
			Count = slot.Count
		};

		if (SaveRules.IsSpecialCategory(slot.Item.Category))
		{
			entry.Data = new SpecialItemData
			{
				Durability = slot.Item.Durability,
				Effects = slot.Item.Effects
			};
		}

		return entry;
	}
	private WorldSourcesFileData CollectItemSources(){
		var file = new WorldSourcesFileData();

		foreach (Node node in GetTree().GetNodesInGroup("item_source"))
		{
			if (node is not ItemSource source || source.IsQueuedForDeletion() || string.IsNullOrWhiteSpace(source.SourceId))
				continue;
			(Vector3 position, _) = source.GetItemSourceObject();
			file.Sources.Add(new SourceEntryData
			{
				Id = source.SourceId, // File key (e.g. "tree"), case-safe
				Position = SaveRules.ToPosArray(position),
				CurrentHealth = source.CurrentHealth,
				IsDepleted = source.IsDepleted,
				RespawnTimer = source.GetRespawnTimer()
			});
		}
		return file;
	}

	private static PlayerStatsFileData CollectPlayerStats(Node3D player){
		var data = new PlayerStatsFileData
		{
			Position = SaveRules.ToPosArray(player.GlobalPosition), 
			Yaw = player.Rotation.Y
		};

		Node3D head = player.GetNodeOrNull<Node3D>("Head");
		if (head != null)
		{
			data.Pitch = head.Rotation.X;
		}

		SurvivalSystem survival = player.GetNodeOrNull<SurvivalSystem>("SurvivalSystem");
		if (survival != null)
		{
			(float health, float stamina, float hunger, int toxicity) = survival.GetPlayerStats(); 
			data.Health = health;
			data.Stamina = stamina;
			data.Hunger = hunger;
			data.Toxicity = toxicity;
		}

		return data;
	}

	public bool LoadWorld(string worldName = null)
	{
		string targetName = string.IsNullOrWhiteSpace(worldName) ? WorldName : worldName.Trim();
		string worldDir = GetWorldDir(targetName);

		WorldMetaData meta = ReadJson<WorldMetaData>($"{worldDir}/world.json");
		if (meta == null)
		{
			GD.PushWarning($"WorldSave: Save '{targetName}' not found at '{worldDir}'.");
			return false;
		}

		WorldName = meta.Name;

		Node3D player = GetTree().GetFirstNodeInGroup("player") as Node3D;
		PlayerStatsFileData stats = ReadJson<PlayerStatsFileData>($"{worldDir}/player/stats.json");
		if (player != null && stats != null)
		{
			ApplyPlayerStats(player, stats);
		}

		InventoryFileData inventoryData = ReadJson<InventoryFileData>($"{worldDir}/player/inventory.json");
		Inventory inventory = player?.GetNodeOrNull<Inventory>("Inventory");
		if (inventory != null && inventoryData != null)
		{
			inventory.ApplySaveData(inventoryData);
		}

		WorldItemsFileData itemsFile = ReadJson<WorldItemsFileData>($"{worldDir}/resources/items.json");
		WorldSourcesFileData sourcesFile = ReadJson<WorldSourcesFileData>($"{worldDir}/resources/sources.json");
		RestoreWorldResources(sourcesFile, itemsFile);

		GD.Print($"WorldSave: Loaded '{WorldName}' (v{meta.Version})");
		return true;
	}

	private void RestoreWorldResources(WorldSourcesFileData sourcesFile, WorldItemsFileData itemsFile)
	{
		Node spawnParent = GetParent()?.GetParent()?.GetNodeOrNull<Node>("Resources")
			?? GetTree().CurrentScene?.GetNodeOrNull<Node>("Resources")
			?? GetParent()?.GetParent()
			?? this;

		if (sourcesFile != null)
		{
			PackedScene sourceScene = GD.Load<PackedScene>(ItemSourceScenePath);
			if (sourceScene != null)
			{
				foreach (Node node in GetTree().GetNodesInGroup("item_source"))
				{
					node.RemoveFromGroup("item_source");
					node.QueueFree();
				}

				if (sourcesFile.Sources != null)
				{
					foreach (SourceEntryData src in sourcesFile.Sources)
					{
						if (src == null || string.IsNullOrWhiteSpace(src.Id))
							continue;

						ItemSource instance = sourceScene.Instantiate<ItemSource>();
						spawnParent.AddChild(instance);
						instance.GlobalPosition = SaveRules.ToVector3(src.Position, instance.GlobalPosition);
						instance.SetSource(src.Id);
						instance.ApplyState(src.CurrentHealth, src.IsDepleted, src.RespawnTimer);
					}
				}
			}
		}

		if (itemsFile != null)
		{
			PackedScene itemScene = GD.Load<PackedScene>(ItemScenePath);
			if (itemScene != null)
			{
				foreach (Node node in GetTree().GetNodesInGroup("item"))
				{
					node.RemoveFromGroup("item");
					node.QueueFree();
				}

				foreach (ItemEntryData entry in itemsFile.Items ?? new List<ItemEntryData>())
				{
					if (entry == null || string.IsNullOrWhiteSpace(entry.Id))
						continue;

					Item instance = itemScene.Instantiate<Item>();
					spawnParent.AddChild(instance);
					instance.GlobalPosition = SaveRules.ToVector3(entry.Position, instance.GlobalPosition);
					instance.SetItem(entry.Id, snapToGround: false);
					instance.ApplyOriginState(SaveRules.ParseOrigin(entry.Origin), entry.IsPickedUp, entry.RespawnTimer);
				}

				foreach (SpecialItemEntryData entry in itemsFile.SpecialItems ?? new List<SpecialItemEntryData>())
				{
					if (entry == null || string.IsNullOrWhiteSpace(entry.Id))
						continue;

					Item instance = itemScene.Instantiate<Item>();
					spawnParent.AddChild(instance);
					instance.GlobalPosition = SaveRules.ToVector3(entry.Position, instance.GlobalPosition);
					instance.SetItem(entry.Id, snapToGround: false);
					instance.ApplySpecialData(entry.Data);
					instance.ApplyOriginState(SaveRules.ParseOrigin(entry.Origin), entry.IsPickedUp, entry.RespawnTimer);
				}
			}
		}
	}


	public static bool DeleteWorld(string worldName)
	{
		if (string.IsNullOrWhiteSpace(worldName))
			return false;

		string absRoot = Path.GetFullPath(ProjectSettings.GlobalizePath(SaveRootDir));
		string absDir = Path.GetFullPath(ProjectSettings.GlobalizePath(GetWorldDir(worldName)));

		string rootWithSep = absRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
		if (!absDir.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
		{
			GD.PushWarning($"WorldSave: Refused to delete path outside saves directory: '{absDir}'.");
			return false;
		}

		if (!Directory.Exists(absDir))
		{
			GD.PushWarning($"WorldSave: Save '{worldName}' not found at '{absDir}'.");
			return false;
		}

		try
		{
			Directory.Delete(absDir, recursive: true);
			if (!string.IsNullOrWhiteSpace(PendingWorldName) &&
				string.Equals(GetWorldDir(PendingWorldName), GetWorldDir(worldName), StringComparison.OrdinalIgnoreCase))
			{
				PendingWorldName = null;
			}
			GD.Print($"WorldSave: Deleted '{worldName}'.");
			return true;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			GD.PushError($"WorldSave: Failed to delete '{worldName}': {ex.Message}");
			return false;
		}
	}

	public static string[] ListWorlds()
	{
		string absRoot = ProjectSettings.GlobalizePath(SaveRootDir);
		if (!Directory.Exists(absRoot))
			return Array.Empty<string>();

		var valid = new List<string>();
		foreach (string dir in Directory.GetDirectories(absRoot))
		{
			if (File.Exists(Path.Combine(dir, "world.json")))
				valid.Add(Path.GetFileName(dir));
		}

		return valid.ToArray();
	}

	private static void ApplyPlayerStats(Node3D player, PlayerStatsFileData stats)
	{
		player.GlobalPosition = SaveRules.ToVector3(stats.Position, new Vector3(0.0f, 1.0f, 0.0f));
		player.Rotation = new Vector3(0.0f, stats.Yaw, 0.0f);

		if (player is CharacterBody3D body)
			body.Velocity = Vector3.Zero;

		Node3D head = player.GetNodeOrNull<Node3D>("Head");
		if (head != null)
			head.Rotation = new Vector3(Mathf.Clamp(stats.Pitch, -1.5f, 1.5f), 0.0f, 0.0f);
		
		SurvivalSystem survival = player.GetNodeOrNull<SurvivalSystem>("SurvivalSystem");
		survival?.SetPlayerStats(stats.Health, stats.Stamina, stats.Hunger, stats.Toxicity);
	}

	private static T ReadJson<T>(string userPath) where T : class
	{
		if (!Godot.FileAccess.FileExists(userPath))
			return null;

		using var file = Godot.FileAccess.Open(userPath, Godot.FileAccess.ModeFlags.Read);
		if (file == null)
			return null;

		try
		{
			return JsonSerializer.Deserialize<T>(file.GetAsText(), JsonOptions);
		}
		catch (JsonException ex)
		{
			GD.PushError($"WorldSave: Invalid JSON in '{userPath}': {ex.Message}");
			return null;
		}
	}
}
