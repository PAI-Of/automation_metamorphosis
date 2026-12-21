using Godot;

/*
Interaction handler:
- Pickup RayCast
- Combat Raycast
	- Melee
	- Ranged
	- Area
*/
public partial class Interaction : Node
{
	public NodePath PickupRayPath = new NodePath("../Head/Camera/PickupRay");
	public NodePath InventoryPath = new NodePath("../Inventory");
	public NodePath SurvivalSystemPath = new NodePath("../SurvivalSystem");
	public NodePath PromptLabelPath = new NodePath("../HUD/InteractionPrompt");

	// Imports
	private RayCast3D PickupRay;
	private Inventory InventorySystem;
	private SurvivalSystem SurvivalSystem;
	private Label PromptLabel;
	private Item CurrentTarget;

	public override void _Ready()
	{
		PickupRay = GetNodeOrNull<RayCast3D>(PickupRayPath);
		InventorySystem = GetNodeOrNull<Inventory>(InventoryPath);
		SurvivalSystem = GetNodeOrNull<SurvivalSystem>(SurvivalSystemPath);
		PromptLabel = GetNodeOrNull<Label>(PromptLabelPath);

		if (InventorySystem == null)
		{
			GD.PushWarning("Interaction: Inventory not found.");
		}

		if (PromptLabel != null)
		{
			PromptLabel.Visible = false;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		UpdatePickupTarget();
	}

	public override void _Input(InputEvent @event)
	{
		if (Input.MouseMode != Input.MouseModeEnum.Captured)
		{
			return;
		}

		if (@event.IsActionPressed("interact") && CurrentTarget != null && IsInstanceValid(CurrentTarget))
		{
			TryPickup(CurrentTarget);

		}

		if (@event.IsActionPressed("consume"))
		{
			TryEating();
		}
	}

	// ------------ //
	//    PICKUP    //
	// ------------ //


	private void UpdatePickupTarget()
	{
		if (PickupRay == null || !PickupRay.IsColliding())
		{
			ClearTarget();
			return;
		}

		GodotObject collider = PickupRay.GetCollider();
		Node target = collider as Node;

		// Resolve Area3D parent
		if (target is Area3D area)
			target = area.GetParent();

		if (target == null || !GodotObject.IsInstanceValid(target))
		{
			ClearTarget();
			return;
		}

		// ITEM
		if (target is Item item)
		{
			CurrentTarget = item;

			ItemFormat data = item.GetItem();
			string itemName = data?.Name;

			if (PromptLabel != null)
			{
				PromptLabel.Visible = true;
				PromptLabel.Text =
					!string.IsNullOrEmpty(itemName) && itemName != "null"
					? $"[E] {itemName}"
					: "";
			}

			return;
		}

		// WATER
		var type = target.GetType();

		var waterProperty = type.GetProperty("IsWater");
		var waterMethod = type.GetMethod("IsWater");

		bool isWater = false;

		if (waterProperty != null)
			isWater = (bool)waterProperty.GetValue(target);

		else if (waterMethod != null)
			isWater = (bool)waterMethod.Invoke(target, null);

		if (isWater)
		{
			InventorySlot selectedSlot = InventorySystem?.GetSelectedItem();

			if (selectedSlot == null ||
				selectedSlot.IsEmpty ||
				selectedSlot.Item?.Id != "bottle")
			{
				ClearTarget();
				return;
			}

			CurrentTarget = null;

			if (PromptLabel != null)
			{
				PromptLabel.Visible = true;
				PromptLabel.Text = "[E] Collect Water";
			}

			return;
		}

		ClearTarget();
	}
	private void TryFilling()
	{
		InventorySystem.RemoveItem("bottle");
		InventorySystem.AddItem("waterbottle");
	}


	private void TryPickup(Item targetItem)
	{
		if (InventorySystem == null)
		{
			return;
		}

		ItemFormat data = targetItem.GetItem();
		string itemId = data?.Id ?? targetItem.ItemId;

		if (string.IsNullOrEmpty(itemId) || itemId == "null")
		{
			return;
		}

		if (!InventorySystem.CanAddItem(itemId))
		{
			if (PromptLabel != null)
			{
				PromptLabel.Text = "Inventory full";
				PromptLabel.Visible = true;
			}
			return;
		}

		string pickedId = targetItem.Pickup();
		if (!string.IsNullOrEmpty(pickedId))
		{
			InventorySystem.AddItem(pickedId);
		}

		ClearTarget();
	}

	private void ClearTarget()
	{
		CurrentTarget = null;
		if (PromptLabel != null)
		{
			PromptLabel.Visible = false;
		}
	}

	// ------------ //
	//    EATING    //
	// ------------ //

	private void TryEating()
	{
		InventorySlot SelectedSlot = InventorySystem.GetSelectedItem();
		ItemFormat item = SelectedSlot.Item;

		if (item.Category == "food")
		{
			if (item.Effects == "toxicity")
			{
				SurvivalSystem.GiveToxicity(1);
			}
			
			SurvivalSystem.AddNutrition((int)item.Nutrition);
			InventorySystem.RemoveItem(item.Id, 1);
		}
	}
}
