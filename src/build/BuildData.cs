using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

public enum BuildType
{
	Machine,
	Structure
}

public enum BuildState
{
	Ghost,
	Complete
}

public enum PlacementMode
{
	Normal, // uses terrain normal
	Alignment // uses steps of rotation
}

public enum MachineState
{
	Idle,
	Processing,
	OutputReady
}

public class BuildItemAmount
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = string.Empty; // itemid

	[JsonPropertyName("quantity")]
	public int Quantity { get; set; }
}

public class BuildDefinition
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = string.Empty;

	[JsonPropertyName("type")]
	public string TypeRaw { get; set; } = "structure";

	[JsonPropertyName("input")]
	public List<BuildItemAmount> Input { get; set; } = new();

	[JsonPropertyName("processing_time")]
	public float ProcessingTime { get; set; } = 1.0f;

	[JsonPropertyName("output")]
	public List<BuildItemAmount> Output { get; set; } = new();

	[JsonPropertyName("devel")]
	public List<BuildItemAmount> Devel { get; set; } = new();

	[JsonIgnore]
	public BuildType Type => BuildDataHelpers.ParseBuildType(TypeRaw);

	public int GetTotalDevelCount()
	{
		if (Devel == null)
			return 0;

		int total = 0;
		foreach (BuildItemAmount item in Devel)
		{
			if (item != null && item.Quantity > 0)
				total += item.Quantity;
		}
		return total;
	}
}

public class ProgressionEntry
{
	[JsonPropertyName("id")]
	public string Id { get; set; } = string.Empty; // buildid

	[JsonPropertyName("required_level")]
	public int RequiredLevel { get; set; }
}

public class ProgressionData
{
	[JsonPropertyName("builds")]
	public List<ProgressionEntry> Builds { get; set; } = new();
}

public static class BuildDataHelpers
{
	public static BuildType ParseBuildType(string value)
	{
		return string.Equals(value?.Trim(), "machine", StringComparison.OrdinalIgnoreCase)
			? BuildType.Machine
			: BuildType.Structure;
	}
}
