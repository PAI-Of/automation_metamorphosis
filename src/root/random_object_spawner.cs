using Godot;

public partial class random_object_spawner : Node3D
{
    private const int MaxMapX = 5;
    private const int MinMapX = -5;
    private const int MaxMapZ = 5;
    private const int MinMapZ = -5;
    private const string ItemScenePath = "res://scenes/item.tscn";

    private PackedScene ItemScene;

    public override void _Ready()
    {
        ItemScene = GD.Load<PackedScene>(ItemScenePath);
		SpawnItem(10);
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
			ItemInstance.Call("SetItem", "pebble");
		}
    }
}