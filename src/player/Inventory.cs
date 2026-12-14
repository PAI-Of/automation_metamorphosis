using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

/*
Inventory = Array of InventorySlot
Exported Functions:
- AddItem(string itemId, int count = 1)
	- checks if it exists in the game
- RemoveItem(string itemId, int count = 1)
- GetItem(int slotIndex) / GetItemCount(string itemId)
- GetInventory() (full inventory snapshot for save system)
- SetInventory(InventorySlot[] savedSlots) (restore inventory for save system)

Internal Functions:
- ItemExists(string itemId, out ItemFormat definition)
*/

public class ItemFormat
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = "null";

	[JsonPropertyName("name")]
	public string Name { get; set; } = "null";

	[JsonPropertyName("category")]
	public string Category { get; set; } = "null";

	[JsonPropertyName("icon")]
	public string Icon { get; set; } = "null";

	[JsonPropertyName("mesh")]
	public string Mesh { get; set; } = string.Empty;

	[JsonPropertyName("maxStack")]
	public int MaxStack { get; set; } = 1;

	[JsonPropertyName("durability")]
	public int Durability { get; set; }

	[JsonPropertyName("isBreakable")]
	public bool IsBreakable { get; set; }

	public ItemFormat Clone()
	{
		return new ItemFormat
		{
			Id = Id,
			Name = Name,
			Category = Category,
			Icon = Icon,
			Mesh = Mesh,
			MaxStack = MaxStack,
			Durability = Durability,
			IsBreakable = IsBreakable
		};
	}
}

public class InventorySlot
{
	[JsonPropertyName("slot")]
	public int Slot { get; set; }

	[JsonPropertyName("item")]
	public ItemFormat Item { get; set; }

	[JsonPropertyName("count")]
	public int Count { get; set; }

	[JsonIgnore]
	public bool IsEmpty => Item == null || Count <= 0;

	public InventorySlot Clone()
	{
		return new InventorySlot
		{
			Slot = Slot,
			Item = Item?.Clone(),
			Count = Count
		};
	}
}

public partial class Inventory : Node
{
	[Signal]
	public delegate void InventoryChangedEventHandler();

	[Export]
	public int SlotCount { get; set; } = 9;

	private InventorySlot[] _slots = Array.Empty<InventorySlot>();
	private readonly Dictionary<string, ItemFormat> _itemCache = new();

	public override void _Ready()
	{
		EnsureInitialized();
	}

	private void EnsureInitialized()
	{
		if (_slots.Length == SlotCount && SlotCount > 0)
		{
			return;
		}

		int size = Math.Max(1, SlotCount);
		_slots = new InventorySlot[size];
		for (int i = 0; i < size; i++)
		{
			_slots[i] = new InventorySlot { Slot = i };
		}
	}

	private bool ItemExists(string itemId, out ItemFormat definition)
	{
		definition = null;
		if (string.IsNullOrWhiteSpace(itemId))
		{
			return false;
		}

		if (_itemCache.TryGetValue(itemId, out ItemFormat cached))
		{
			definition = cached;
			return true;
		}

		string path = $"res://assets/items/{itemId}.json";
		if (!FileAccess.FileExists(path))
		{
			GD.PushWarning($"Item does not exist: {path}");
			return false;
		}

		using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
		if (file == null)
		{
			return false;
		}

		ItemFormat parsed = JsonSerializer.Deserialize<ItemFormat>(file.GetAsText());
		if (parsed == null)
		{
			return false;
		}

		if (string.IsNullOrEmpty(parsed.Id) || parsed.Id == "null")
		{
			parsed.Id = itemId;
		}

		if (parsed.MaxStack <= 0)
		{
			parsed.MaxStack = 1;
		}

		_itemCache[itemId] = parsed;
		definition = parsed;
		return true;
	}

	public bool CanAddItem(string itemId, int count = 1)
	{
		EnsureInitialized();
		if (count <= 0 || !ItemExists(itemId, out ItemFormat def))
		{
			return false;
		}

		int remaining = count;
		int maxStack = Math.Max(1, def.MaxStack);

		for (int i = 0; i < _slots.Length; i++)
		{
			InventorySlot slot = _slots[i];
			if (slot.IsEmpty)
			{
				remaining -= maxStack;
			}
			else if (slot.Item.Id == def.Id && slot.Count < maxStack)
			{
				remaining -= (maxStack - slot.Count);
			}

			if (remaining <= 0)
			{
				return true;
			}
		}

		return false;
	}

	public bool AddItem(string itemId, int count = 1)
	{
		EnsureInitialized();
		if (count <= 0 || !ItemExists(itemId, out ItemFormat def))
		{
			return false;
		}

		if (!CanAddItem(itemId, count))
		{
			return false;
		}

		int remaining = count;
		int maxStack = Math.Max(1, def.MaxStack);

		// First pass: stack into existing matching slots
		for (int i = 0; i < _slots.Length && remaining > 0; i++)
		{
			InventorySlot slot = _slots[i];
			if (!slot.IsEmpty && slot.Item.Id == def.Id && slot.Count < maxStack)
			{
				int space = maxStack - slot.Count;
				int toAdd = Math.Min(space, remaining);
				slot.Count += toAdd;
				remaining -= toAdd;
			}
		}

		// Second pass: fill empty slots
		for (int i = 0; i < _slots.Length && remaining > 0; i++)
		{
			InventorySlot slot = _slots[i];
			if (slot.IsEmpty)
			{
				int toAdd = Math.Min(maxStack, remaining);
				slot.Item = def.Clone();
				slot.Count = toAdd;
				remaining -= toAdd;
			}
		}

		EmitSignal(SignalName.InventoryChanged);
		return true;
	}

	public bool RemoveItem(string itemId, int count = 1)
	{
		EnsureInitialized();
		if (count <= 0 || string.IsNullOrWhiteSpace(itemId))
		{
			return false;
		}

		if (GetItemCount(itemId) < count)
		{
			return false;
		}

		int remaining = count;
		for (int i = 0; i < _slots.Length && remaining > 0; i++)
		{
			InventorySlot slot = _slots[i];
			if (slot.IsEmpty || slot.Item.Id != itemId)
			{
				continue;
			}

			int toRemove = Math.Min(slot.Count, remaining);
			slot.Count -= toRemove;
			remaining -= toRemove;

			if (slot.Count <= 0)
			{
				slot.Item = null;
				slot.Count = 0;
			}
		}

		EmitSignal(SignalName.InventoryChanged);
		return true;
	}

	public bool RemoveItemAt(int slotIndex, int count = 1)
	{
		EnsureInitialized();
		if (count <= 0 || slotIndex < 0 || slotIndex >= _slots.Length)
		{
			return false;
		}

		InventorySlot slot = _slots[slotIndex];
		if (slot.IsEmpty || slot.Count < count)
		{
			return false;
		}

		slot.Count -= count;
		if (slot.Count <= 0)
		{
			slot.Item = null;
			slot.Count = 0;
		}

		EmitSignal(SignalName.InventoryChanged);
		return true;
	}

	public InventorySlot GetItem(int slotIndex)
	{
		EnsureInitialized();
		if (slotIndex < 0 || slotIndex >= _slots.Length)
		{
			return null;
		}

		return _slots[slotIndex].Clone();
	}

	public int GetItemCount(string itemId)
	{
		EnsureInitialized();
		if (string.IsNullOrWhiteSpace(itemId))
		{
			return 0;
		}

		int total = 0;
		for (int i = 0; i < _slots.Length; i++)
		{
			InventorySlot slot = _slots[i];
			if (!slot.IsEmpty && slot.Item.Id == itemId)
			{
				total += slot.Count;
			}
		}

		return total;
	}

	public InventorySlot[] GetInventory()
	{
		EnsureInitialized();
		var copy = new InventorySlot[_slots.Length];
		for (int i = 0; i < _slots.Length; i++)
		{
			copy[i] = _slots[i].Clone();
		}
		return copy;
	}

	public void SetInventory(InventorySlot[] savedSlots)
	{
		EnsureInitialized();

		for (int i = 0; i < _slots.Length; i++)
		{
			_slots[i] = new InventorySlot { Slot = i };
		}

		if (savedSlots != null)
		{
			for (int i = 0; i < savedSlots.Length; i++)
			{
				InventorySlot saved = savedSlots[i];
				if (saved == null || saved.Slot < 0 || saved.Slot >= _slots.Length)
				{
					continue;
				}

				if (saved.IsEmpty)
				{
					continue;
				}

				ItemFormat itemData = saved.Item.Clone();
				if (ItemExists(itemData.Id, out ItemFormat canonical))
				{
					itemData.Name = canonical.Name;
					itemData.Category = canonical.Category;
					itemData.Icon = canonical.Icon;
					itemData.Mesh = canonical.Mesh;
					itemData.MaxStack = canonical.MaxStack;
					itemData.IsBreakable = canonical.IsBreakable;
				}

				_slots[saved.Slot] = new InventorySlot
				{
					Slot = saved.Slot,
					Item = itemData,
					Count = Math.Clamp(saved.Count, 1, Math.Max(1, itemData.MaxStack))
				};
			}
		}

		EmitSignal(SignalName.InventoryChanged);
	}
}
