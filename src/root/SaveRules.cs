using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

public partial class SaveRules : Node
{
	public const string WorldVersion = "005";
	public static readonly HashSet<string> SpecialCategories = new(StringComparer.OrdinalIgnoreCase)
	{
		"armor", 
		"tools",
		"potions"
	};

	public static float[] ToPosArray(Vector3 v) => new[] { v.X, v.Y, v.Z };
	public static Vector3 ToVector3(float[] arr, Vector3 fallback)
	{
		if (arr == null || arr.Length < 3)
			return fallback;

		return new Vector3(arr[0], arr[1], arr[2]);
	}

	public static string OriginToString(ItemOrigin origin)
	{
		return origin == ItemOrigin.Dropped ? "dropped" : "natural";
	}

	public static ItemOrigin ParseOrigin(string value)
	{
		return string.Equals(value?.Trim(), "dropped", StringComparison.OrdinalIgnoreCase)
			? ItemOrigin.Dropped : ItemOrigin.Natural;
	}

	public static bool IsSpecialCategory(string category)
	{
		return !string.IsNullOrWhiteSpace(category) && SpecialCategories.Contains(category.Trim());
	}
}

public class WorldMetaData
{
	[JsonPropertyName("name")] public string Name { get; set; } = "World Name";
	[JsonPropertyName("version")] public string Version { get; set; } = SaveRules.WorldVersion;
}

public class WorldItemsFileData
{
	[JsonPropertyName("items")] public List<ItemEntryData> Items { get; set; } = new();
	[JsonPropertyName("special_items")] public List<SpecialItemEntryData> SpecialItems { get; set; } = new();
}

public class ItemEntryData
{
	[JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
	[JsonPropertyName("position")] public float[] Position { get; set; } = new float[3];

	[JsonPropertyName("origin")] public string Origin { get; set; } = "natural";
	[JsonPropertyName("is_picked_up")] public bool IsPickedUp { get; set; }
	[JsonPropertyName("respawn_timer")] public float RespawnTimer { get; set; }

}

public class SpecialItemEntryData
{
	[JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
	[JsonPropertyName("position")] public float[] Position { get; set; } = new float[3];
	[JsonPropertyName("origin")] public string Origin { get; set; } = "natural";
	[JsonPropertyName("is_picked_up")] public bool IsPickedUp { get; set; }
	[JsonPropertyName("respawn_timer")] public float RespawnTimer { get; set; }
	[JsonPropertyName("data")] public SpecialItemData Data { get; set; } = new();
}

public class SpecialItemData
{
	[JsonPropertyName("durability")] public int Durability { get; set; }
	[JsonPropertyName("effects")] public string Effects { get; set; }
}

public class InventoryFileData
{
	[JsonPropertyName("main_slots")] public List<InventorySlotSaveData> MainSlots { get; set; } = new();
	[JsonPropertyName("hotbar_slots")] public List<InventorySlotSaveData> HotbarSlots { get; set; } = new();

	[JsonPropertyName("selected_hotbar_index")] public int SelectedHotbarIndex { get; set; }
	[JsonPropertyName("armor_slots")] public Dictionary<string, InventorySlotSaveData> ArmorSlots { get; set; } = new();
}

public class InventorySlotSaveData
{
	[JsonPropertyName("slot")] public int Slot { get; set; }
	[JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
	[JsonPropertyName("count")] public int Count { get; set; }

	[JsonPropertyName("data")]
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public SpecialItemData Data { get; set; }
}

public class WorldSourcesFileData
{
	[JsonPropertyName("sources")] public List<SourceEntryData> Sources { get; set; } = new();
}

public class SourceEntryData
{
	[JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
	[JsonPropertyName("position")] public float[] Position { get; set; } = new float[3];
	[JsonPropertyName("current_health")] public int CurrentHealth { get; set; } 
	[JsonPropertyName("is_depleted")] public bool IsDepleted { get; set; } 
	[JsonPropertyName("respawn_timer")] public float RespawnTimer { get; set; }
}

public class PlayerStatsFileData
{
	[JsonPropertyName("position")] public float[] Position {get; set;} = new[] { 0f, 1f, 0f };
	[JsonPropertyName("yaw")] public float Yaw {get; set;}
	[JsonPropertyName("pitch")] public float Pitch {get; set;}
	[JsonPropertyName("is_crouching")] public bool IsCrouching { get; set; }

	[JsonPropertyName("health")] public float Health { get; set; } = 100f;
	[JsonPropertyName("stamina")] public float Stamina {get; set;} = 100f;
	[JsonPropertyName("hunger")] public float Hunger { get; set; } = 100f;
	[JsonPropertyName("toxicity")] public int Toxicity {get; set;}
	[JsonPropertyName("starvation")] public float Starvation { get; set; } = 1f;
	[JsonPropertyName("is_dead")] public bool IsDead { get; set; }
}
