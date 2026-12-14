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
	[Export] public NodePath PickupRayPath { get; set; } = new NodePath("../Head/Camera/PickupRay");
	[Export] public NodePath InventoryPath { get; set; } = new NodePath("../Inventory");
	[Export] public NodePath PromptLabelPath { get; set; } = new NodePath("../HUD/InteractionPrompt");

	private RayCast3D _pickupRay;
	private Inventory _inventory;
	private Label _promptLabel;
	private Item _currentTarget;

	public override void _Ready()
	{
		_pickupRay = GetNodeOrNull<RayCast3D>(PickupRayPath);
		_inventory = GetNodeOrNull<Inventory>(InventoryPath);
		_promptLabel = GetNodeOrNull<Label>(PromptLabelPath);

		if (_pickupRay != null)
		{
			_pickupRay.Enabled = true;
			_pickupRay.CollideWithAreas = true;
		}
		else
		{
			GD.PushWarning("Interaction: PickupRay not found.");
		}

		if (_inventory == null)
		{
			GD.PushWarning("Interaction: Inventory not found.");
		}

		if (_promptLabel != null)
		{
			_promptLabel.Visible = false;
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

		if (@event.IsActionPressed("interact") && _currentTarget != null && IsInstanceValid(_currentTarget))
		{
			TryPickup(_currentTarget);
		}
	}

	private void UpdatePickupTarget()
	{
		if (_pickupRay == null || !_pickupRay.IsColliding())
		{
			ClearTarget();
			return;
		}

		GodotObject collider = _pickupRay.GetCollider();
		Item targetItem = collider as Item;
		if (targetItem == null && collider is Area3D area)
		{
			targetItem = area.GetParent() as Item;
		}

		if (targetItem == null || !IsInstanceValid(targetItem))
		{
			ClearTarget();
			return;
		}

		_currentTarget = targetItem;
		ItemFormat data = targetItem.GetItem();

		if (_promptLabel != null)
		{
			string itemName = data?.Name;
			_promptLabel.Text = !string.IsNullOrEmpty(itemName) && itemName != "null"
				? $"Press [E] to pickup {itemName}"
				: "Press [E] to pickup";
			_promptLabel.Visible = true;
		}
	}

	private void TryPickup(Item targetItem)
	{
		if (_inventory == null)
		{
			return;
		}

		ItemFormat data = targetItem.GetItem();
		string itemId = data?.Id ?? targetItem.ItemId;

		if (string.IsNullOrEmpty(itemId) || itemId == "null")
		{
			return;
		}

		if (!_inventory.CanAddItem(itemId))
		{
			if (_promptLabel != null)
			{
				_promptLabel.Text = "Inventory full";
				_promptLabel.Visible = true;
			}
			return;
		}

		string pickedId = targetItem.Pickup();
		if (!string.IsNullOrEmpty(pickedId))
		{
			_inventory.AddItem(pickedId);
		}

		ClearTarget();
	}

	private void ClearTarget()
	{
		_currentTarget = null;
		if (_promptLabel != null)
		{
			_promptLabel.Visible = false;
		}
	}
}
