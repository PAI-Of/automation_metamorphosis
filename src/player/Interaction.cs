using Godot;
using System;
using System.Collections.Generic;

public interface IInteractable
{
	bool CanInteract(InteractionContext Context);
	string GetPrompt(InteractionContext Context);

	InteractionResult Interact(InteractionContext Context);
}

public interface IInteractionHandler
{
	bool CanHandle(Node target);
	bool CanInteract(Node target, InteractionContext Context);
	string GetPrompt(Node target, InteractionContext Context);

	InteractionResult Interact(Node target, InteractionContext Context);
}

public readonly struct InteractionResult
{
	public bool Success {get;}
	public string Message {get;}
	public bool ClearTarget {get;}

	private InteractionResult(bool success, string message, bool clearTarget)
	{
		Success = success;
		Message = message;
		ClearTarget = clearTarget;
	}

	public static InteractionResult Ok(string message = null, bool clearTarget = false) => new (true, message, clearTarget);

	public static InteractionResult Fail(string message = null) => new(false, message, false);
}

public sealed class InteractionContext
{
	public Inventory Inventory {get;}
	public SurvivalSystem Survival { get;}
	public int BaseResourceDamage { get; }
	public int WeakToolResourceDamage { get; }

	public InteractionContext(
		Inventory inventory,
		SurvivalSystem survival,
		int baseResourceDamage = 10,
		int weakToolResourceDamage = 25)
	{
		Inventory = inventory;
		Survival = survival;
		BaseResourceDamage = Math.Max(1, baseResourceDamage);
		WeakToolResourceDamage = Math.Max(BaseResourceDamage, weakToolResourceDamage);
	}
	public InventorySlot SelectedSlot => Inventory?.GetSelectedItem();


	public bool IsHolding(string itemId)
	{
		InventorySlot slot = SelectedSlot;
		return slot != null 
			&& !slot.IsEmpty
			&& string.Equals(slot.Item?.Id, itemId, StringComparison.OrdinalIgnoreCase);
	}
}


public sealed class InteractableNodeHandler : IInteractionHandler
{
	public bool CanHandle(Node target) => target is IInteractable;

	public bool CanInteract(Node target, InteractionContext Context) => target is IInteractable interactable && interactable.CanInteract(Context); 

	public string GetPrompt(Node target, InteractionContext Context) => target is IInteractable interactable ? interactable.GetPrompt(Context) : string.Empty;

	public InteractionResult Interact(Node target, InteractionContext Context) => target is IInteractable interactable ? interactable.Interact(Context) : InteractionResult.Fail();
}


public sealed class ItemInteractionHandler : IInteractionHandler
{
	public bool CanHandle(Node target) => target is Item;

	public bool CanInteract(Node target, InteractionContext Context)
	{
		if (target is not Item item || !GodotObject.IsInstanceValid(item) || item.IsPickedUp)
		{
			return false;
		}
		string itemId = GetValidItemId(item);
		return !string.IsNullOrEmpty(itemId);
	}

	public string GetPrompt(Node target, InteractionContext Context)
	{
		if (target is not Item item)
		{
			return string.Empty;
		}

		string itemName = item.GetItem()?.Name; 
		return IsValidValue(itemName) ? $"[E] {itemName}" : string.Empty;
	}

	public InteractionResult Interact(Node target, InteractionContext Context)
	{
		if (target is not Item item || !GodotObject.IsInstanceValid(item))
		{
			return InteractionResult.Fail();
		}

		if (Context.Inventory == null)
		{
			return InteractionResult.Fail();
		}

		string itemId = GetValidItemId(item);
		if (string.IsNullOrEmpty(itemId))
		{
			return InteractionResult.Fail();
		}

		if (!Context.Inventory.CanAddItem(itemId))
		{
			return InteractionResult.Fail("inventory full");
		}

		string pickedId = item.Pickup();
		if (string.IsNullOrEmpty(pickedId))
		{
			return InteractionResult.Fail();
		}

		Context.Inventory.AddItem(pickedId);
		return InteractionResult.Ok(clearTarget: true);
	}

	private static string GetValidItemId(Item item)
	{
		string id = item.GetItem()?.Id;
		if (!IsValidValue(id))
		{
			id = item.ItemId;
		}

		return IsValidValue(id) ? id : string.Empty;
	}

	private static bool IsValidValue(string value) => !string.IsNullOrEmpty(value) && value != "null";
}

public sealed class WaterInteractionHandler : IInteractionHandler
{
	public bool CanHandle(Node target) => target is Watersource;

	public bool CanInteract(Node target, InteractionContext Context)
		=> target is Watersource && Context.IsHolding("bottle");

	public string GetPrompt(Node target, InteractionContext Context)
		=> Context.IsHolding("bottle") ? "[E] Collect Water" : string.Empty;

	public InteractionResult Interact(Node target, InteractionContext Context)
	{
		if (Context.Inventory == null)
		{
			return InteractionResult.Fail();
		}

		if (!Context.IsHolding("bottle"))
		{
			return InteractionResult.Fail();
		}

		if (!Context.Inventory.CanAddItem("waterbottle"))
		{
			return InteractionResult.Fail("inventory full");
		}

		if (!Context.Inventory.RemoveItem("bottle", 1))
		{
			return InteractionResult.Fail();
		}

		if (!Context.Inventory.AddItem("waterbottle", 1))
		{
			Context.Inventory.AddItem("bottle", 1);
			return InteractionResult.Fail("Inventory full");
		}
		return InteractionResult.Ok();
	}
}

public sealed class ItemSourceInteractionHandler : IInteractionHandler
{
	public bool CanHandle(Node target) => target is ItemSource;

	public bool CanInteract(Node target, InteractionContext Context)
		=> target is ItemSource source && GodotObject.IsInstanceValid(source) && !source.IsDepleted;

	public string GetPrompt(Node target, InteractionContext Context)
	{
		if (target is not ItemSource source || source.IsDepleted)
		{
			return string.Empty;
		}

		return $"[E] {source.Verb} {source.DisplayName} ({source.CurrentHealth}/{source.MaxHealth})";
	}

	public InteractionResult Interact(Node target, InteractionContext Context)
	{
		if (target is not ItemSource source || !GodotObject.IsInstanceValid(source) || source.IsDepleted)
		{
			return InteractionResult.Fail();
		}

		bool usingWeakTool = !string.IsNullOrWhiteSpace(source.WeakTool) && Context.IsHolding(source.WeakTool);
		int damage = usingWeakTool ? Context.WeakToolResourceDamage : Context.BaseResourceDamage;

		bool depleted = source.GiveDamage(damage);
		return InteractionResult.Ok(clearTarget: depleted);
	}
}

public partial class Interaction : Node
{
	[Export] public NodePath PickupRayPath { get; set; } = new NodePath("../Head/Camera/PickupRay");
	[Export] public NodePath InventoryPath { get; set; } = new NodePath("../Inventory");
	[Export] public NodePath SurvivalSystemPath { get; set; } = new NodePath("../SurvivalSystem");
	[Export] public NodePath PromptPath { get; set; } = new NodePath("../HUD/InteractionPrompt");
	[Export] public float FeedbackDuration { get; set; } = 1.5f;
	[Export] public int ResourceBaseDamage { get; set; } = 10;
	[Export] public int ResourceWeakToolDamage { get; set; } = 25;
	[Export] public float DropForwardDistance { get; set; } = 1.5f;
	[Export] public float DropHeightOffset { get; set; } = 0.25f;

	private RayCast3D PickupRay;
	private Inventory InventorySystem;
	private SurvivalSystem SurvivalSystem;
	private Label PromptLabel;

	private InteractionContext Context;
	private const string ItemScenePath = "res://scenes/item.tscn";
	private PackedScene ItemScene;

	private readonly List<IInteractionHandler> Handlers = new();
	private readonly Dictionary<string, Action<ItemFormat, InteractionContext>> ConsumeEffects = new(StringComparer.OrdinalIgnoreCase);

	private Node CurrentTarget;
	private IInteractionHandler CurrentHandler;
	private float FeedbackTimer;

	public override void _Ready()
	{
		PickupRay = GetNodeOrNull<RayCast3D>(PickupRayPath);
		InventorySystem = GetNodeOrNull<Inventory>(InventoryPath);
		SurvivalSystem = GetNodeOrNull<SurvivalSystem>(SurvivalSystemPath);
		PromptLabel = GetNodeOrNull<Label>(PromptPath);
		ItemScene = ResourceLoader.Exists(ItemScenePath)
			? GD.Load<PackedScene>(ItemScenePath) : null;

		if (PickupRay == null || InventorySystem  == null || SurvivalSystem == null)
		{
			GD.PushWarning("Interaction: inventory, pickup or survivalsystem is not found");
		}

		Context = new InteractionContext(InventorySystem, SurvivalSystem, ResourceBaseDamage, ResourceWeakToolDamage);

		RegisterDefaultHandlers();
		RegisterDefaultConsumeEffects();
		SetPrompt(string.Empty);
	}

	private void RegisterDefaultHandlers()
	{
		Handlers.Add(new InteractableNodeHandler());
		Handlers.Add(new ItemInteractionHandler());
		Handlers.Add(new WaterInteractionHandler());
		Handlers.Add(new ItemSourceInteractionHandler());
	}

	private void RegisterDefaultConsumeEffects()
	{
		ConsumeEffects["toxicity"] = (item, Context) =>
		{
			Context.Survival?.GiveToxicity(0);
		};
	}

	public void RegisterHandler(IInteractionHandler handler)
	{
		if (handler != null && !Handlers.Contains(handler))
		{
			Handlers.Insert(0, handler);
		}
	}

	public void RegisterConsumeEffect(string effectId, Action<ItemFormat, InteractionContext> effect)
	{
		if (!string.IsNullOrWhiteSpace(effectId) && effect != null)
		{
			ConsumeEffects[effectId] = effect;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (FeedbackTimer > 0f)
		{
			FeedbackTimer -= (float)delta;
		}

		if (Input.MouseMode != Input.MouseModeEnum.Captured)
		{
			ClearTarget(clearFeedback: true);
			return;
		}

		UpdateTarget();
	}

	public override void _Input(InputEvent @event)
	{
		if (Input.MouseMode != Input.MouseModeEnum.Captured)
		{
			return;
		}

		if (@event.IsActionPressed("interact"))
		{
			TryInteract();
		}

		if (@event.IsActionPressed("consume"))
		{
			TryConsume();
		}

		if (@event.IsActionPressed("drop_item"))
		{
			TryDropSelected();
		}
	}

	private void TryDropSelected()
	{
		if (InventorySystem == null)
			return;

		DropItem(isHotbar: true, slotIndex: InventorySystem.SelectedHotbarIndex, count: 1);
	}

	public bool DropItem(bool isHotbar, int slotIndex, int count = 1)
	{
		if (InventorySystem == null || ItemScene == null || count <= 0)
		{
			return false;
		}

		InventorySlot taken = InventorySystem.TakeFromSlot(isHotbar, slotIndex, count);
		if (taken == null || taken.IsEmpty || taken.Item == null)
		{
			return false;
		}

		SpawnDroppedItem(taken.Item, taken.Count);
		return true;
	}

	private void SpawnDroppedItem(ItemFormat itemData, int count)
	{
		Node3D player = GetParentOrNull<Node3D>();
		if (player == null || itemData == null || string.IsNullOrWhiteSpace(itemData.Id))
		{
			return;
		}

		Node spawnParent = GetTree().CurrentScene?.GetNodeOrNull<Node>("Resources")
			?? player.GetParent()
			?? GetTree().CurrentScene;

		if (spawnParent == null)
		{
			return;
		}

		Vector3 forward = -player.GlobalTransform.Basis.Z;
		Node3D head = player.GetNodeOrNull<Node3D>("Head");

		if (head != null)
		{
			forward = -head.GlobalTransform.Basis.Z;
		}

		forward.Y = 0.0f;
		forward = forward.LengthSquared() > 0.00001f ? forward.Normalized() : Vector3.Forward;

		Vector3 spawnPos = player.GlobalPosition + forward * DropForwardDistance + Vector3.Up * DropHeightOffset;
	
		for (int i = 0; i < count; i++)
		{
			Item instance = ItemScene.Instantiate<Item>();
			instance.Origin = ItemOrigin.Dropped;
			spawnParent.AddChild(instance);
			instance.GlobalPosition = spawnPos;
			instance.SetItem(itemData.Id);

			if (SaveRules.IsSpecialCategory(itemData.Category))
			{
				instance.ApplySpecialData(new SpecialItemData
				{
					Durability = itemData.Durability,
					Effects = itemData.Effects
				});
			}
		}
	}

	private void UpdateTarget()
	{
		if (PickupRay == null || !PickupRay.IsColliding())
		{
			ClearTarget();
			return;
		}

		Node target = ResolveTargetNode(PickupRay.GetCollider());
		if (target == null || !IsInstanceValid(target))
		{
			ClearTarget();
			return;
		}

		IInteractionHandler handler = FindHandler(target);
		if (handler == null || !handler.CanInteract(target, Context))
		{
			ClearTarget();
			return;
		}

		CurrentTarget = target;
		CurrentHandler = handler;

		if (FeedbackTimer <= 0f)
		{
			string prompt = handler.GetPrompt(target, Context);
			SetPrompt(prompt);
		}
	}

	private static Node ResolveTargetNode(GodotObject collider)
	{
		if (collider is not Node node)
		{
			return null;
		}

		if (node is IInteractable || node is Item || node is Watersource || node is ItemSource)
		{
			return node;
		}

		if (node is Area3D area)
		{
			return area.GetParent();
		}

		return node;
	}

	private IInteractionHandler FindHandler(Node target)
	{
		for (int i = 0; i < Handlers.Count; i++)
		{
			if (Handlers[i].CanHandle(target))
			{
				return Handlers[i];
			}
		}

		return null;
	}

	private void TryInteract()
	{
		if (CurrentTarget == null || CurrentHandler == null || !IsInstanceValid(CurrentTarget))
		{
			ClearTarget();
			return;
		}

		if (!CurrentHandler.CanInteract(CurrentTarget, Context))
		{
			ClearTarget();
			return;
		}

		InteractionResult result = CurrentHandler.Interact(CurrentTarget, Context);

		if (!string.IsNullOrEmpty(result.Message))
		{
			showFeedback(result.Message);
		}

		if (result.ClearTarget)
		{
			ClearTarget();
		}
	}

	private void ClearTarget(bool clearFeedback = false)
	{
		CurrentTarget = null;
		CurrentHandler = null;

		if (clearFeedback)
		{
			FeedbackTimer = 0f;
		}

		if (FeedbackTimer <= 0f)
		{
			SetPrompt(string.Empty);
		}
	}

	private void showFeedback(string message)
	{
		FeedbackTimer = Math.Max(0f, FeedbackDuration);
		SetPrompt(message);
	}

	private void SetPrompt(string text)
	{
		if (PromptLabel == null)
		{
			return;
		}

		bool hasText = !string.IsNullOrEmpty(text);
		PromptLabel.Text = hasText ? text : string.Empty;
		PromptLabel.Visible = hasText;
	}

	private void TryConsume()
	{
		if (InventorySystem == null || SurvivalSystem == null)
		{
			return;
		}

		InventorySlot selectedSlot = InventorySystem.GetSelectedItem();

		if (selectedSlot == null || selectedSlot.IsEmpty || selectedSlot.Item == null)
		{
			return;
		}

		ItemFormat item = selectedSlot.Item; 
		if (!string.Equals(item.Category, "food", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		int nutrition = item.Nutrition ?? 0;
		if (nutrition > 0)
		{
			SurvivalSystem.AddNutrition(nutrition);
		}

		if (item.Effects == "toxicity")
		{
			SurvivalSystem.GiveToxicity(1);
		}
		
		InventorySystem.RemoveItem(item.Id, 1);
	}
}
