using System.Collections.Generic;
using Godot;

public partial class random_object_spawner : Node3D
{
    private const int MaxMapX = 20;
    private const int MinMapX = -20;
    private const int MaxMapZ = 20;
    private const int MinMapZ = -20;
    private const string ItemScenePath = "res://scenes/item.tscn";

    private PackedScene ItemScene;

    private Dictionary<string, int> SpawnTable = new()
    {
        { "pebble", 70 },
        { "mushroom", 20 },
        { "fungi", 100 } 
    };

    public override void _Ready()
    {
        ItemScene = GD.Load<PackedScene>(ItemScenePath);
		SpawnItem(20);
    } 

    private string GetRandomItem()
    {
        int TotalWeight = 0;
        
        foreach (var Item in SpawnTable)
            TotalWeight += Item.Value;

        int RandomValue = GD.RandRange(1, TotalWeight);

        foreach (var Item in SpawnTable)
        {
            RandomValue -= Item.Value;

            if (RandomValue <= 0)
                return Item.Key;
        }

        return "pebble";
    }

    public void SpawnItem(int count)
    {
        int YPos = 1;

        if (ItemScene is null)
        {
            GD.PushWarning("item scene not found");
            return;
        }

		for (int i = 0; i < count; i++)
		{
			int XPos = GD.RandRange(MinMapX, MaxMapX);
			int ZPos = GD.RandRange(MinMapZ, MaxMapZ);

			var ItemInstance = ItemScene.Instantiate<Node3D>();
			AddChild(ItemInstance);
			ItemInstance.GlobalPosition = new Vector3(XPos, YPos, ZPos);
			ItemInstance.Call("SetItem", GetRandomItem());
		}
    }
}