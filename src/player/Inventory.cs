using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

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

	[JsonPropertyName("nutrition")]
	public int? Nutrition { get; set; }

	[JsonPropertyName("effects")]
	public string Effects { get; set; }

	[JsonPropertyName("defense")]
	public int? Defense { get; set; }

	/* Creates and returns a deep copy of this item definition with all metadata fields preserved. */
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
			IsBreakable = IsBreakable,
			Nutrition = Nutrition,
			Effects = Effects,
			Defense = Defense
		};
	}
}

public class InventorySlot
{
	[JsonPropertyName("Slot")]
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

	[Signal]
	public delegate void HotbarSelectionChangedEventHandler();

	[Export]
	public int SlotCount { get; set; } = 42;

	public const int HotbarSlotCount = 10;
	private readonly InventorySlot[] HotbarSlots = CreateHotbarSlots();

	private InventorySlot[] Slots = Array.Empty<InventorySlot>();
	private readonly Dictionary<string, InventorySlot> ArmorSlots = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, ItemFormat> ItemCache = new();
	private static readonly string[] ArmorSlotNames = { "Helmet", "Chestplate", "Leggings", "Boots" };

	/*========
	HOTBAR
	==========*/ 
	public bool TransferToHotbar(int InventoryIndex, int HotbarIndex)
	{
		return TransferSlots(false, InventoryIndex, true, HotbarIndex);
	}

	public bool MergeMainSlots(int sourceIndex, int targetIndex)
	{
		return TransferSlots(false, sourceIndex, false, targetIndex);
	}

	public bool TransferSlots(bool sourceIsHotbar, int sourceIndex, bool targetIsHotbar, int targetIndex)
	{
		EnsureInitialized();
		if (sourceIsHotbar == targetIsHotbar && sourceIndex == targetIndex)
			return false;

		InventorySlot[] sourceArray = sourceIsHotbar ? HotbarSlots : Slots;
		InventorySlot[] targetArray = targetIsHotbar ? HotbarSlots : Slots;

		if (sourceIndex < 0 || sourceIndex >= sourceArray.Length)
			return false;

		if (targetIndex < 0 || targetIndex >= targetArray.Length)
			return false;

		InventorySlot source = sourceArray[sourceIndex];
		InventorySlot target = targetArray[targetIndex];

		if (source.IsEmpty)
			return false;

		if (!MergeSlots(source, target))
		{
			(source.Item, target.Item) = (target.Item, source.Item);
			(source.Count, target.Count) = (target.Count, source.Count);
		}

		EmitSignal(SignalName.InventoryChanged);
		return true;
	}

	private static InventorySlot[] CreateHotbarSlots()
	{
		InventorySlot[] Slots = new InventorySlot[HotbarSlotCount];

		for (int i = 0; i < HotbarSlotCount; i++)
		{
			Slots[i] = new InventorySlot { Slot = i };
		}

		return Slots;
	}

	public InventorySlot GetHotbarItem(int index)
	{
		if (index < 0 || index >= HotbarSlotCount)
			return null;

		return HotbarSlots[index].Clone();
	}

	public InventorySlot GetSelectedItem()
	{
		return GetHotbarItem(SelectedHotbarIndex);
	}

	public int SelectedHotbarIndex { get; private set; } = 0;

	public InventorySlot SelectedItem
	{
		get
		{
			EnsureInitialized();

			InventorySlot Selected = HotbarSlots[SelectedHotbarIndex].Clone();

			Selected.Slot = SelectedHotbarIndex;
			
			return Selected;
		}
	}

	public void SelectHotbarSlot(int index)
	{
		EnsureInitialized();

		if (index < 0 || index >= HotbarSlotCount)
			return;

		if (SelectedHotbarIndex == index)
			return;

		SelectedHotbarIndex = index;
		EmitSignal(SignalName.HotbarSelectionChanged);
	}

	/* Moves the selected hotbar slot by delta, wrapping around HotbarSlotCount. */
	public void CycleHotbarSlot(int delta)
	{
		EnsureInitialized();

		if (delta == 0)
			return;

		int nextIndex = ((SelectedHotbarIndex + delta) % HotbarSlotCount + HotbarSlotCount) % HotbarSlotCount;
		SelectHotbarSlot(nextIndex);
	}


	// idk

	public override void _Ready()
	{
		EnsureInitialized();
	}

	/* Ensures both the 42-slot main inventory array and the 4 armor slots are initialized before any read or write. */
	private void EnsureInitialized()
	{
		/* Initialize the main inventory slots if the array has not been created or its size changed. */
		if (Slots.Length != SlotCount || SlotCount <= 0)
		{
			int Size = Math.Max(1, SlotCount);
			Slots = new InventorySlot[Size];
			for (int Index = 0; Index < Size; Index++)
			{
				Slots[Index] = new InventorySlot { Slot = Index };
			}
		}

		/* Initialize any missing armor slot entries for Helmet, Chestplate, Leggings, and Boots. */
		if (ArmorSlots.Count < ArmorSlotNames.Length)
		{
			for (int Index = 0; Index < ArmorSlotNames.Length; Index++)
			{
				string SlotName = ArmorSlotNames[Index];
				/* Add an empty InventorySlot only if this armor slot key is not already present. */
				if (!ArmorSlots.ContainsKey(SlotName))
				{
					ArmorSlots[SlotName] = new InventorySlot { Slot = Index };
				}
			}
		}
	}

	/* Returns a cloned snapshot of the requested armor slot (Helmet, Chestplate, Leggings, or Boots), or null if invalid. */
	public InventorySlot GetArmorSlot(string SlotName)
	{
		EnsureInitialized();
		/* Reject empty or unknown armor slot names to avoid dictionary lookup errors. */
		if (string.IsNullOrWhiteSpace(SlotName) || !ArmorSlots.TryGetValue(SlotName, out InventorySlot SlotData))
		{
			return null;
		}

		return SlotData.Clone();
	}

	private bool ItemExists(string ItemID, out ItemFormat definition)
	{
		definition = null;
		if (string.IsNullOrWhiteSpace(ItemID))
		{
			return false;
		}

		if (ItemCache.TryGetValue(ItemID, out ItemFormat cached))
		{
			definition = cached;
			return true;
		}

		string path = $"res://assets/items/{ItemID}.json";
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
			parsed.Id = ItemID;
		}

		if (parsed.MaxStack <= 0)
		{
			parsed.MaxStack = 1;
		}

		ItemCache[ItemID] = parsed;
		definition = parsed;
		return true;
	}

	public bool CanAddItem(string ItemID, int count = 1)
	{
		EnsureInitialized();
		if (count <= 0 || !ItemExists(ItemID, out ItemFormat def))
		{
			return false;
		}

		int remaining = count;
		int maxStack = Math.Max(1, def.MaxStack);

		remaining -= GetAvailableStackSpace(HotbarSlots, def, maxStack);
		if (remaining <= 0)
		{
			return true;
		}

		for (int i = 0; i < Slots.Length; i++)
		{
			InventorySlot Slot = Slots[i];
			if (Slot.IsEmpty)
			{
				remaining -= maxStack;
			}
			else if (CanStack(Slot.Item, def) && Slot.Count < maxStack)
			{
				remaining -= (maxStack - Slot.Count);
			}

			if (remaining <= 0)
			{
				return true;
			}
		}

		return false;
	}

	public bool AddItem(string ItemID, int count = 1)
	{
		EnsureInitialized();
		if (count <= 0 || !ItemExists(ItemID, out ItemFormat def))
		{
			return false;
		}

		if (!CanAddItem(ItemID, count))
		{
			return false;
		}

		int remaining = count;
		int maxStack = Math.Max(1, def.MaxStack);

		remaining = FillExistingStacks(HotbarSlots, def, maxStack, remaining);
		remaining = FillExistingStacks(Slots, def, maxStack, remaining);

		for (int i = 0; i < Slots.Length && remaining > 0; i++)
		{
			InventorySlot Slot = Slots[i];
			if (Slot.IsEmpty)
			{
				int toAdd = Math.Min(maxStack, remaining);
				Slot.Item = def.Clone();
				Slot.Count = toAdd;
				remaining -= toAdd;
			}
		}

		EmitSignal(SignalName.InventoryChanged);
		return true;
	}

	public bool RemoveItem(string ItemID, int count = 1)
	{
		EnsureInitialized();
		if (count <= 0 || string.IsNullOrWhiteSpace(ItemID))
		{
			return false;
		}

		if (GetItemCount(ItemID) < count)
		{
			return false;
		}

		int remaining = count;
		remaining = RemoveFromSlots(Slots, ItemID, remaining);
		remaining = RemoveFromSlots(HotbarSlots, ItemID, remaining);

		EmitSignal(SignalName.InventoryChanged);
		return true;
	}

	private static int RemoveFromSlots(InventorySlot[] targetSlots, string itemId, int remaining)
	{
		for (int i = 0; i < targetSlots.Length && remaining > 0; i++)
		{
			InventorySlot Slot = targetSlots[i];
			if (Slot.IsEmpty || Slot.Item.Id != itemId)
			{
				continue;
			}

			int toRemove = Math.Min(Slot.Count, remaining);
			Slot.Count -= toRemove;
			remaining -= toRemove;

			if (Slot.Count <= 0)
			{
				Slot.Item = null;
				Slot.Count = 0;
			}
		}

		return remaining;
	}

	public bool RemoveItemAt(int slotIndex, int count = 1)
	{
		EnsureInitialized();
		if (count <= 0 || slotIndex < 0 || slotIndex >= Slots.Length)
		{
			return false;
		}

		InventorySlot Slot = Slots[slotIndex];
		if (Slot.IsEmpty || Slot.Count < count)
		{
			return false;
		}

		Slot.Count -= count;
		if (Slot.Count <= 0)
		{
			Slot.Item = null;
			Slot.Count = 0;
		}

		EmitSignal(SignalName.InventoryChanged);
		return true;
	}

	public InventorySlot GetItem(int slotIndex)
	{
		EnsureInitialized();
		if (slotIndex < 0 || slotIndex >= Slots.Length)
		{
			return null;
		}

		return Slots[slotIndex].Clone();
	}

	public int GetItemCount(string ItemID)
	{
		EnsureInitialized();
		if (string.IsNullOrWhiteSpace(ItemID))
		{
			return 0;
		}

		int total = 0;
		for (int i = 0; i < Slots.Length; i++)
		{
			InventorySlot Slot = Slots[i];
			if (!Slot.IsEmpty && Slot.Item.Id == ItemID)
			{
				total += Slot.Count;
			}
		}

		for (int i = 0; i < HotbarSlots.Length; i++)
		{
			InventorySlot Slot = HotbarSlots[i];
			if (!Slot.IsEmpty && Slot.Item.Id == ItemID)
			{
				total += Slot.Count;
			}
		}

		return total;
	}

	public InventorySlot[] GetInventory()
	{
		EnsureInitialized();
		var copy = new InventorySlot[Slots.Length];
		for (int i = 0; i < Slots.Length; i++)
		{
			copy[i] = Slots[i].Clone();
		}
		return copy;
	}

	public void SetInventory(InventorySlot[] savedSlots)
	{
		EnsureInitialized();

		for (int i = 0; i < Slots.Length; i++)
		{
			Slots[i] = new InventorySlot { Slot = i };
		}

		if (savedSlots != null)
		{
			for (int i = 0; i < savedSlots.Length; i++)
			{
				InventorySlot saved = savedSlots[i];
				if (saved == null || saved.Slot < 0 || saved.Slot >= Slots.Length)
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
					itemData.Nutrition = canonical.Nutrition;
					itemData.Effects = canonical.Effects;
					itemData.Defense = canonical.Defense;
				}

				Slots[saved.Slot] = new InventorySlot
				{
					Slot = saved.Slot,
					Item = itemData,
					Count = Math.Clamp(saved.Count, 1, Math.Max(1, itemData.MaxStack))
				};
			}
		}

		EmitSignal(SignalName.InventoryChanged);
	}
	
	public void ApplySaveData(InventoryFileData data)
	{
		EnsureInitialized();

		for (int i = 0; i < Slots.Length; i++)
			Slots[i] = new InventorySlot { Slot = i };

		for (int i = 0; i < HotbarSlots.Length; i++)
			HotbarSlots[i] = new InventorySlot { Slot = i };

		for (int i = 0; i < ArmorSlotNames.Length; i++)
			ArmorSlots[ArmorSlotNames[i]] = new InventorySlot { Slot = i };

		if (data != null)
		{
			RestoreSlotArray(Slots, data.MainSlots);
			RestoreSlotArray(HotbarSlots, data.HotbarSlots);

			if (data.ArmorSlots != null)
			{
				foreach (var kvp in data.ArmorSlots)
				{
					if (ArmorSlots.ContainsKey(kvp.Key) && kvp.Value != null)
					{
						InventorySlot restored = BuildSlotFromSave(kvp.Value, ArmorSlots[kvp.Key].Slot);
						if (restored != null)
							ArmorSlots[kvp.Key] = restored;
					}
				}
			}
			SelectedHotbarIndex = Mathf.Clamp(data.SelectedHotbarIndex, 0, HotbarSlotCount - 1);
		}

		EmitSignal(SignalName.InventoryChanged);
		EmitSignal(SignalName.HotbarSelectionChanged);
	}

	private void RestoreSlotArray(InventorySlot[] target, List<InventorySlotSaveData> saved)
	{
		if (saved == null)
			return;

		foreach (InventorySlotSaveData entry in saved)
		{
			if (entry == null || entry.Slot < 0 || entry.Slot >= target.Length)
				continue;

			InventorySlot built = BuildSlotFromSave(entry, entry.Slot);
			if (built != null)
				target[entry.Slot] = built;
		}
	}

	private InventorySlot BuildSlotFromSave(InventorySlotSaveData entry, int slotIndex)
	{
		if (string.IsNullOrWhiteSpace(entry.Id) || !ItemExists(entry.Id, out ItemFormat canonical))
			return null;

		ItemFormat item = canonical.Clone(); 
		if (entry.Data != null && SaveRules.IsSpecialCategory(item.Category))
		{
			item.Durability = entry.Data.Durability;
			item.Effects = entry.Data.Effects;
		}

		return new InventorySlot
		{
			Slot = slotIndex,
			Item = item,
			Count = Math.Clamp(entry.Count, 1, Math.Max(1, item.MaxStack))
		};
	}
	
	private static bool CanStack(ItemFormat a, ItemFormat b)
	{
		if (a == null || b == null)
			return false; 
		
		if (!string.Equals(a.Id, b.Id, StringComparison.OrdinalIgnoreCase))
			return false;

		if (Math.Max(1, a.MaxStack) <= 1 || Math.Max(1, b.MaxStack) <= 1)
			return false;
		
		if (SaveRules.IsSpecialCategory(a.Category) || SaveRules.IsSpecialCategory(b.Category))
		{
			return a.Durability == b.Durability && string.Equals(a.Effects, b.Effects, StringComparison.Ordinal);
		}

		return true;
	}

	private static bool MergeSlots(InventorySlot source, InventorySlot destination)
	{
		if (source == null || destination == null || source.IsEmpty || destination.IsEmpty)
			return false;

		if (!CanStack(source.Item, destination.Item))
			return false;

		int maxStack = Math.Min(Math.Max(1, source.Item.MaxStack), Math.Max(1, destination.Item.MaxStack));
		int space = maxStack - destination.Count;

		if (space <= 0)
			return false;

		int toMove = Math.Min(space, source.Count);
		destination.Count += toMove;
		source.Count -= toMove;

		if (source.Count <= 0)
		{
			source.Item = null;
			source.Count = 0;
		}

		return true;
	}

	public static int GetAvailableStackSpace(InventorySlot[] targetSlots, ItemFormat def, int maxStack)
	{
		int space = 0;
		for (int i = 0; i < targetSlots.Length; i++)
		{
			InventorySlot Slot = targetSlots[i];
			if (!Slot.IsEmpty && CanStack(Slot.Item, def) && Slot.Count < maxStack)
			{
				space += maxStack - Slot.Count;
			}
		}
		return space;
	}

	private static int FillExistingStacks(InventorySlot[] targetSlots, ItemFormat def, int maxStack, int remaining)
	{
		for (int i = 0; i < targetSlots.Length && remaining > 0; i++)
		{
			InventorySlot Slot = targetSlots[i];
			if (!Slot.IsEmpty && CanStack(Slot.Item, def) && Slot.Count < maxStack)
			{
				int space = maxStack - Slot.Count;
				int toAdd = Math.Min(space, remaining);
				Slot.Count += toAdd;
				remaining -= toAdd;
			}
		}
		return remaining;
	}

	public InventorySlot TakeFromSlot(bool isHotbar, int slotIndex, int count = 1)
	{
		EnsureInitialized();
		if (count <= 0)
			return null;

		InventorySlot[] targetArray = isHotbar ? HotbarSlots : Slots;
		if (slotIndex < 0 || slotIndex >= targetArray.Length)
			return null;

		InventorySlot slot = targetArray[slotIndex];
		if (slot.IsEmpty || slot.Item == null)
			return null;

		int toTake = Math.Min(slot.Count, count);
		var taken = new InventorySlot
		{
			Slot = slotIndex,
			Item = slot.Item.Clone(),
			Count = toTake
		};

		slot.Count -= toTake;
		if (slot.Count <= 0)
		{
			slot.Item = null;
			slot.Count = 0;
		}

		EmitSignal(SignalName.InventoryChanged);
		return taken;
	}

	public InventorySlot TakeFromSelectedHotbar(int count = 1)
	{
		return TakeFromSlot(true, SelectedHotbarIndex, count);
	}
}
