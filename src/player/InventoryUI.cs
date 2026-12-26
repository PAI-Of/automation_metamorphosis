using System.Collections.Generic;
using Godot;

public partial class InventoryUI : Control
{
	private static readonly string[] ArmorSlotNames = {"", "", "", ""};
	private static readonly Color UnselectedRimColor = new Color(1f, 1f, 1f, 0.25f);

	private static readonly Color SelectedRimColor = Colors.White; 

	public NodePath InventoryPath = new NodePath("../../Inventory");
	public NodePath InteractionPath = new NodePath("../../Interaction");

	private Inventory InventorySystem;
	private Interaction InteractionSystem;
	private Button DropButton;
	private readonly List<SlotWidget> MainSlots = new();

	private readonly Dictionary<string, SlotWidget> ArmorSlots = new();
	
	private SlotWidget SelectedSlot; 
	private PanelContainer DescriptionPanel;
	private Label NameLabel, DurabilityLabel, CategoryLabel, QuantityLabel;

	private readonly List<SlotWidget> HotbarSlots = new();
	private bool PendingFromHotbar;
	private int PendingSlotIndex = -1;


	private sealed class SlotWidget
	{
		public TextureRect Slot; 
		public TextureRect Rim; 
		public TextureRect Icon; 
		public Label Count, Fallback;
		public InventorySlot Data;
	}

	public override void _Ready()
	{
		BindSceneNodes();
		Visible = false;
		DescriptionPanel.Visible = true; 
		ClearSelection();

		InventorySystem = GetNodeOrNull<Inventory>(InventoryPath);
		InteractionSystem = GetNodeOrNull<Interaction>(InteractionPath);

		if (DropButton != null)
		{
			DropButton.Pressed += OnDropButtonPressed;
		}

		if (InteractionSystem == null)
		{
			GD.PushWarning("ioverlay: interaction node not found");
		}

		if (InventorySystem != null)
		{
			InventorySystem.InventoryChanged += RefreshAllSlots;
			RefreshAllSlots();
		} else {
			GD.PushWarning("ioverlay: node not found");	
		}
	}

	public override void _ExitTree()
	{
		if (InventorySystem != null && IsInstanceValid(InventorySystem))
			InventorySystem.InventoryChanged -= RefreshAllSlots;

		if (DropButton != null && IsInstanceValid(DropButton))
			DropButton.Pressed -= OnDropButtonPressed;
	}

	public override void _Input(InputEvent Event)
	{
		if (Event == null)
			return;

		if (Visible && Event.IsActionPressed("pause"))
		{
			Disable();
			GetViewport().SetInputAsHandled();
			return;
		}

		if (Event.IsActionPressed("inventory"))
		{
			if (Visible) Disable(); 
			else Enable();
			GetViewport().SetInputAsHandled();	
		}
	}

	public void Enable()
	{
		Visible = true;
		DescriptionPanel.Visible = true; 
		ClearSelection();
		RefreshAllSlots();
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	public void Disable()
	{
		Visible = false;
		ClearSelection();
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	private void BindSceneNodes()
	{
		DescriptionPanel = GetNode<PanelContainer>("%ItemDescriptionPanel");
		NameLabel = GetNode<Label>("%NameLabel");
		DurabilityLabel = GetNode<Label>("%DurabilityLabel");
		CategoryLabel = GetNode<Label>("%CategoryLabel");
		QuantityLabel = GetNode<Label>("%QuantityLabel");
		DropButton = GetNodeOrNull<Button>("%DropButton");

		foreach (Node Child in GetNode("%ArmorSlots").GetChildren())
			if (Child is PanelContainer Panel) 
				ArmorSlots[Panel.Name] = BindSlot(Panel);
		
		foreach (Node Child in GetNode("%SlotGrid").GetChildren())
			if (Child is PanelContainer Panel)
				MainSlots.Add(BindSlot(Panel));

		foreach (Node Child in GetNode("%HotbarSlots").GetChildren())
			if (Child is PanelContainer Panel)
				HotbarSlots.Add(BindSlot(Panel));
	}
	private SlotWidget BindSlot(PanelContainer Panel)
	{
		var Widget = new SlotWidget
		{
			Slot = Panel.GetNode<TextureRect>("SlotRect"),
			Rim = Panel.GetNode<TextureRect>("RimRect"),
			Icon = Panel.GetNode<TextureRect>("Margin/IconRect"),
			Count = Panel.GetNode<Label>("Margin/CountLabel"),
			Fallback = Panel.GetNode<Label>("Margin/FallbackLabel")
		};

		Widget.Rim.Modulate = UnselectedRimColor;
		Panel.GuiInput += (InputEvent Event) => OnSlotGuiInput(Widget, Event);
		return Widget;
	}

	private void OnSlotGuiInput(SlotWidget Widget, InputEvent Event)
	{
		if (!Visible || Event is not InputEventMouseButton MouseEvent)
			return;

		if (!MouseEvent.Pressed)
			return;

		if (MouseEvent.ButtonIndex != MouseButton.Left)
			return;

		int mainIndex = MainSlots.IndexOf(Widget);
		int hotbarIndex = mainIndex < 0 ? HotbarSlots.IndexOf(Widget) : -1;

		if (mainIndex < 0 && hotbarIndex < 0)
			return;

		bool clickedIsHotbar = hotbarIndex >= 0;
		int clickedIndex = clickedIsHotbar ? hotbarIndex : mainIndex;

		if (PendingSlotIndex >= 0)
		{
			if (PendingFromHotbar != clickedIsHotbar || PendingSlotIndex != clickedIndex)
			{
				InventorySystem.TransferSlots(PendingFromHotbar, PendingSlotIndex, clickedIsHotbar, clickedIndex);
			}

			ClearSelection();
			AcceptEvent();
			return;
		}

		if (clickedIsHotbar)
		{
			InventorySystem.SelectHotbarSlot(clickedIndex);
		}

		if (Widget.Data != null && !Widget.Data.IsEmpty)
		{
			SelectSlot(Widget);
			PendingFromHotbar = clickedIsHotbar;
			PendingSlotIndex = clickedIndex;
		}
		else
		{
			ClearSelection();
		}

		AcceptEvent();
	}

	private void OnDropButtonPressed()
	{
		if (InteractionSystem == null || InventorySystem == null || PendingSlotIndex < 0)
			return;

		if (!InteractionSystem.DropItem(PendingFromHotbar, PendingSlotIndex, 1))
			return;

		InventorySlot remaining = PendingFromHotbar
			? InventorySystem.GetHotbarItem(PendingSlotIndex)
			: InventorySystem.GetItem(PendingSlotIndex);

		if (remaining == null || remaining.IsEmpty)
		{
			ClearSelection();
		}
		else
		{
			SlotWidget widget = PendingFromHotbar ? HotbarSlots[PendingSlotIndex] : MainSlots[PendingSlotIndex];
			SelectSlot(widget);
		}
	}

	private void SelectSlot(SlotWidget Widget)
	{
		if (Widget == null || Widget.Data == null || Widget.Data.IsEmpty)
		{
			ClearSelection();
			return;
		}

		SelectedSlot = Widget;
		UpdateSlotRims();
		UpdateDropButtonState();
		ShowItemDescription(Widget.Data);
	}

	private void ClearSelection()
	{
		SelectedSlot = null;
		PendingFromHotbar = false;
		PendingSlotIndex = -1;
		UpdateSlotRims();
		UpdateDropButtonState();
		ClearItemDescription();
	}

	private void UpdateDropButtonState()
	{
		if (DropButton != null)
		{
			DropButton.Disabled = SelectedSlot == null || SelectedSlot.Data == null || SelectedSlot.Data.IsEmpty;
		}
	}

	private void UpdateSlotRims()
	{
		foreach (SlotWidget Widget in MainSlots)
			Widget.Rim.Modulate = Widget == SelectedSlot ? SelectedRimColor : UnselectedRimColor;

		foreach (SlotWidget Widget in ArmorSlots.Values)
			Widget.Rim.Modulate = Widget == SelectedSlot ? SelectedRimColor : UnselectedRimColor;

		foreach (SlotWidget Widget in HotbarSlots)
			Widget.Rim.Modulate = Widget == SelectedSlot 
				? SelectedRimColor
				: UnselectedRimColor;
	}

	private void RefreshAllSlots()
	{
		if (InventorySystem == null)
			return;

		for (int i = 0; i < MainSlots.Count; i++)
			ApplySlotVisual(MainSlots[i], InventorySystem.GetItem(i), string.Empty);
		
		foreach (string SlotName in ArmorSlotNames)
			if (ArmorSlots.TryGetValue(SlotName, out SlotWidget Widget))
				ApplySlotVisual(Widget, InventorySystem.GetArmorSlot(SlotName), SlotName);
		
		if (SelectedSlot != null)
		{
			if (SelectedSlot.Data == null || SelectedSlot.Data.IsEmpty)
				ClearSelection();
			else 
				ShowItemDescription(SelectedSlot.Data);
		}

		for (int i = 0; i < HotbarSlots.Count; i++)
		{
			InventorySlot Data = InventorySystem.GetHotbarItem(i);

			ApplySlotVisual(HotbarSlots[i], Data, string.Empty);
		}

	}

	private void ApplySlotVisual(SlotWidget Widget, InventorySlot Data, string EmptyFallback)
	{
		Widget.Data = Data;
		if (Data == null || Data.IsEmpty)
		{
			Widget.Icon.Texture = null;
			Widget.Count.Text = string.Empty;
			Widget.Fallback.Text = EmptyFallback;
			return;
		}

		string IconPath = Data.Item.Icon;
		Texture2D Loaded = !string.IsNullOrWhiteSpace(IconPath) && IconPath != "null" && ResourceLoader.Exists(IconPath)
			? GD.Load<Texture2D>(IconPath) : null;

		Widget.Icon.Texture = Loaded;
		Widget.Fallback.Text = Loaded == null ? Data.Item.Name : string.Empty;
		Widget.Count.Text = Data.Count > 1 ? Data.Count.ToString() : string.Empty;
	}

	private void ClearItemDescription()
	{
		NameLabel.Text = string.Empty;
		CategoryLabel.Text = string.Empty;
		QuantityLabel.Text = string.Empty;
		DurabilityLabel.Text = string.Empty;
	}

	private void ShowItemDescription(InventorySlot Data)
	{
		if (Data == null || Data.IsEmpty)
		{
			ClearItemDescription();
			return;
		}

		ItemFormat Item = Data.Item;
		NameLabel.Text = $"Name: {Item.Name}";
		CategoryLabel.Text = $"Category: {Item.Category}";
		QuantityLabel.Text = $"Quantity: {Data.Count}";
		DurabilityLabel.Text = Item.IsBreakable ? $"Durability: {Item.Durability}" : "Durability: unbreakable";
	}
}
