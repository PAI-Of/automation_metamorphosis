using Godot;
using System;
using System.IO;
using System.Text.Json;

public partial class WorldSelector : Control
{
	private const string WorldScenePath = "res://scenes/world.tscn";
	private const string LoadWorldButtonScenePath = "res://scenes/load_world_button.tscn";
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		WriteIndented = true
	};

	[Export] public PackedScene LoadWorldButtonScene;

	private TextureButton CreateWorldButton;
	private LineEdit WorldNameInput;
	private VBoxContainer WorldList;
	private TextureButton LoadWorldTemplate;

	public override void _Ready()
	{
		CreateWorldButton = GetNodeOrNull<TextureButton>("CreateWorld");
		WorldNameInput = GetNodeOrNull<LineEdit>("WorldNameInput");
		WorldList = GetNodeOrNull<VBoxContainer>("WorldListScroll/WorldList");
		LoadWorldTemplate = GetNodeOrNull<TextureButton>("LoadWorld");

		LoadWorldButtonScene ??= GD.Load<PackedScene>(LoadWorldButtonScenePath);

		if (CreateWorldButton != null)
		{
			CreateWorldButton.Pressed += OnCreateWorldPressed;
		}

		RefreshWorldList();
	}

	public override void _ExitTree()
	{
		if (CreateWorldButton != null && IsInstanceValid(CreateWorldButton))
		{
			CreateWorldButton.Pressed -= OnCreateWorldPressed;
		}
	}

	public void RefreshWorldList()
	{
		if (WorldList == null)
		{
			GD.PushWarning("WorldSelector: WorldList container not found.");
			return;
		}

		foreach (Node child in WorldList.GetChildren())
		{
			WorldList.RemoveChild(child);
			child.QueueFree();
		}

		string[] worlds = SaveSystem.ListWorlds();
		foreach (string dirName in worlds)
		{
			TextureButton button = CreateLoadWorldButton();
			if (button == null)
			{
				GD.PushWarning("WorldSelector: Failed to create load world button.");
				return;
			}

			button.Visible = true;
			button.CustomMinimumSize = new Vector2(775, 75);

			Label label = button.GetNodeOrNull<Label>("Label");
			if (label != null)
			{
				label.Text = GetWorldDisplayName(dirName);
			}

			string targetWorld = dirName;
			button.Pressed += () => OnLoadWorldPressed(targetWorld);
			WorldList.AddChild(button);
		}
	}

	private void OnCreateWorldPressed()
	{
		string requestedName = WorldNameInput?.Text.Trim();
		if (string.IsNullOrWhiteSpace(requestedName))
		{
			requestedName = GenerateDefaultWorldName();
		}

		string worldDir = SaveSystem.GetWorldDir(requestedName);
		string metaUserPath = $"{worldDir}/world.json";
		string metaAbsPath = ProjectSettings.GlobalizePath(metaUserPath);

		if (File.Exists(metaAbsPath))
		{
			GD.PushWarning($"WorldSelector: World '{requestedName}' already exists.");
			return;
		}

		string absDir = Path.GetDirectoryName(metaAbsPath);
		if (!string.IsNullOrEmpty(absDir))
		{
			Directory.CreateDirectory(absDir);
		}

		var meta = new WorldMetaData
		{
			Name = requestedName,
			Version = SaveRules.WorldVersion
		};

		File.WriteAllText(metaAbsPath, JsonSerializer.Serialize(meta, JsonOptions));

		if (WorldNameInput != null)
		{
			WorldNameInput.Text = string.Empty;
		}

		RefreshWorldList();
		GD.Print($"WorldSelector: Created world '{requestedName}'.");
	}

	private void OnLoadWorldPressed(string worldName)
	{
		SaveSystem.PendingWorldName = worldName;
		Error err = GetTree().ChangeSceneToFile(WorldScenePath);
		if (err != Error.Ok)
		{
			SaveSystem.PendingWorldName = null;
			GD.PushError($"WorldSelector: Failed to load scene '{WorldScenePath}': {err}");
		}
	}

	private TextureButton CreateLoadWorldButton()
	{
		if (LoadWorldButtonScene != null)
		{
			return LoadWorldButtonScene.Instantiate<TextureButton>();
		}

		if (LoadWorldTemplate != null)
		{
			return LoadWorldTemplate.Duplicate() as TextureButton;
		}

		return null;
	}

	private static string GetWorldDisplayName(string dirName)
	{
		string metaAbsPath = ProjectSettings.GlobalizePath($"{SaveSystem.GetWorldDir(dirName)}/world.json");
		if (!File.Exists(metaAbsPath))
		{
			return dirName;
		}

		try
		{
			WorldMetaData meta = JsonSerializer.Deserialize<WorldMetaData>(File.ReadAllText(metaAbsPath), JsonOptions);
			return string.IsNullOrWhiteSpace(meta?.Name) ? dirName : meta.Name;
		}
		catch (JsonException)
		{
			return dirName;
		}
	}

	private static string GenerateDefaultWorldName()
	{
		int index = 1;
		while (File.Exists(ProjectSettings.GlobalizePath($"{SaveSystem.GetWorldDir($"World {index}")}/world.json")))
		{
			index++;
		}

		return $"World {index}";
	}
}
