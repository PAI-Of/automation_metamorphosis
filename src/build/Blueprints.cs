using System.Collections.Generic;
using Godot;

public partial class Blueprints : Node {

	[Signal]
	public delegate void LevelChangedEventHandler(int level);
	[Signal]
	public delegate void ExperienceChangedEventHandler(float xp);

	public Dictionary<string, int> RequiredLevels = [];

	public const string ProgressionPath = "res://assets/builds/progression.json";
	public int CurrentLevel = 0;
	public float Experience = 0.0f;

	void LoadProgression()
	{
		RequiredLevels = [];

		if (!Godot.FileAccess.FileExists(ProgressionPath))
		{
			GD.PushWarning("prog file not found");
			return;
		}

		string filecontent_str = FileAccess.Open(ProgressionPath, FileAccess.ModeFlags.Read).GetAsText();

		Variant filecontent_json = Json.ParseString(filecontent_str);
		
	}

	public bool IsUnlocked(string buildId)
	{
		return false;
	}

	public string[] GetUnlockedBuildIds()
	{
		return [];	
	}

	public void AddExperience(float xp)
	{
		Experience += xp;
	}

	public override void _Ready()
	{
		LoadProgression();
	}
}
