using Godot;

public partial class random_object_spawner : Node3D
{
    private const int MaxMapX = 10;
    private const int MinMapX = -10;
    private const int MaxMapZ = 10;
    private const int MinMapZ = -10;
    private const string ItemScenePath = "res://scenes/item.tscn";

    private PackedScene ItemScene;

    public override void _Ready()
    {
        ItemScene = GD.Load<PackedScene>(ItemScenePath);
    }

    public void SpawnItem()
    {
        int XPos = GD.RandRange(MinMapX, MaxMapX);
        int ZPos = GD.RandRange(MinMapZ, MaxMapZ);
        int YPos = 1;

        if (ItemScene is null)
        {
            GD.PushWarning("item scene not found");
            return;
        }

        var ItemInstance = ItemScene.Instantiate<Node3D>();
        AddChild(ItemInstance);
        ItemInstance.GlobalPosition = new Vector3(XPos, YPos, ZPos);
        ItemInstance.Call("SetItem", "pebble");
    }
}