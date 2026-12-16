using System.Collections.Generic;
using Godot;

/* Displays the 10-slot HUD hotbar and cycles selection with the mouse scroll wheel. */
public partial class HotbarUI : Control
{
	private static readonly Color UnselectedRimColor = new Color(1f, 1f, 1f, 0.25f);
	private static readonly Color SelectedRimColor = Colors.White;

	[Export]
	public NodePath InventoryPath { get; set; } = new NodePath("../../Inventory");

	[Export]
	public NodePath InventoryOverlayPath { get; set; } = new NodePath("../../InventoryOverlay");

	[Export]
	public float ScrollCooldownSeconds { get; set; } = 0.05f;

	[Export]
	public bool AutoHideWhenIdle { get; set; } = true;

	[Export]
	public float IdleHideDelaySeconds { get; set; } = 1.0f;

	private Inventory InventorySystem;
	private Control InventoryOverlay;
	private Label SelectedItemLabel;
	private readonly List<SlotWidget> HotbarSlots = new();

	private ulong LastScrollTimeMsec;
	private double IdleTimerSeconds;

	private sealed class SlotWidget
	{
		public TextureRect Rim;
		public TextureRect Icon;
		public Label Count;
		public Label Fallback;
		public InventorySlot Data;
	}

	public override void _Ready()
	{
		BindSceneNodes();

		InventorySystem = GetNodeOrNull<Inventory>(InventoryPath);
		InventoryOverlay = GetNodeOrNull<Control>(InventoryOverlayPath);

		if (InventorySystem != null)
		{
			InventorySystem.InventoryChanged += RefreshSlots;
			InventorySystem.HotbarSelectionChanged += OnHotbarSelectionChanged;
			RefreshSlots();
		}
		else
		{
			GD.PushWarning("HotbarUI: Inventory node not found.");
		}

		Visible = !AutoHideWhenIdle;
	}

	public override void _ExitTree()
	{
		if (InventorySystem != null && IsInstanceValid(InventorySystem))
		{
			InventorySystem.InventoryChanged -= RefreshSlots;
			InventorySystem.HotbarSelectionChanged -= OnHotbarSelectionChanged;
		}
	}

	public override void _Process(double delta)
	{
		if (InventoryOverlay != null && InventoryOverlay.Visible)
		{
			Visible = false;
			return;
		}

		if (!AutoHideWhenIdle)
		{
			Visible = true;
			return;
		}

		if (Visible)
		{
			IdleTimerSeconds -= delta;
			if (IdleTimerSeconds <= 0.0)
			{
				Visible = false;
			}
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (InventorySystem == null || @event is not InputEventMouseButton mouseEvent || !mouseEvent.Pressed)
		{
			return;
		}

		if (Input.MouseMode != Input.MouseModeEnum.Captured)
		{
			return;
		}

		if (InventoryOverlay != null && InventoryOverlay.Visible)
		{
			return;
		}

		int step = mouseEvent.ButtonIndex switch
		{
			MouseButton.WheelUp => 1,
			MouseButton.WheelDown => -1,
			_ => 0
		};

		if (step == 0)
		{
			return;
		}

		ulong nowMsec = Time.GetTicksMsec();
		ulong cooldownMsec = (ulong)Mathf.Max(0, Mathf.RoundToInt(ScrollCooldownSeconds * 1000.0f));
		if (nowMsec - LastScrollTimeMsec < cooldownMsec)
		{
			GetViewport().SetInputAsHandled();
			return;
		}

		LastScrollTimeMsec = nowMsec;
		InventorySystem.CycleHotbarSlot(step);
		RevealIfAutoHiding();
		GetViewport().SetInputAsHandled();
	}

	private void BindSceneNodes()
	{
		SelectedItemLabel = GetNodeOrNull<Label>("%SelectedItemLabel");

		Node slotsContainer = GetNode("%HotbarSlots");
		foreach (Node child in slotsContainer.GetChildren())
		{
			if (child is PanelContainer panel)
			{
				panel.MouseFilter = MouseFilterEnum.Ignore;
				HotbarSlots.Add(new SlotWidget
				{
					Rim = panel.GetNode<TextureRect>("RimRect"),
					Icon = panel.GetNode<TextureRect>("Margin/IconRect"),
					Count = panel.GetNode<Label>("Margin/CountLabel"),
					Fallback = panel.GetNode<Label>("Margin/FallbackLabel")
				});
			}
		}
	}

	private void OnHotbarSelectionChanged()
	{
		UpdateSelectionVisuals();
		RevealIfAutoHiding();
	}

	private void RevealIfAutoHiding()
	{
		if (!AutoHideWhenIdle)
		{
			return;
		}

		if (InventoryOverlay == null || !InventoryOverlay.Visible)
		{
			Visible = true;
			IdleTimerSeconds = IdleHideDelaySeconds;
		}
	}

	private void RefreshSlots()
	{
		if (InventorySystem == null)
		{
			return;
		}

		for (int i = 0; i < HotbarSlots.Count; i++)
		{
			ApplySlotVisual(HotbarSlots[i], InventorySystem.GetHotbarItem(i));
		}

		UpdateSelectionVisuals();
	}

	private void UpdateSelectionVisuals()
	{
		if (InventorySystem == null)
		{
			return;
		}

		int selectedIndex = InventorySystem.SelectedHotbarIndex;
		for (int i = 0; i < HotbarSlots.Count; i++)
		{
			HotbarSlots[i].Rim.Modulate = i == selectedIndex ? SelectedRimColor : UnselectedRimColor;
		}

		if (SelectedItemLabel != null)
		{
			InventorySlot selectedData = selectedIndex >= 0 && selectedIndex < HotbarSlots.Count
				? HotbarSlots[selectedIndex].Data
				: null;
			SelectedItemLabel.Text = selectedData != null && !selectedData.IsEmpty
				? selectedData.Item.Name
				: string.Empty;
		}
	}

	private static void ApplySlotVisual(SlotWidget widget, InventorySlot data)
	{
		widget.Data = data;
		if (data == null || data.IsEmpty)
		{
			widget.Icon.Texture = null;
			widget.Count.Text = string.Empty;
			widget.Fallback.Text = string.Empty;
			return;
		}

		string iconPath = data.Item.Icon;
		Texture2D loaded = !string.IsNullOrWhiteSpace(iconPath) && iconPath != "null" && ResourceLoader.Exists(iconPath)
			? GD.Load<Texture2D>(iconPath)
			: null;

		widget.Icon.Texture = loaded;
		widget.Fallback.Text = loaded == null ? data.Item.Name : string.Empty;
		widget.Count.Text = data.Count > 1 ? data.Count.ToString() : string.Empty;
	}
}
