using Godot;
using System.Text.Json.Nodes;

/*
Item is spawned TSCN with:
- itemid

Exported Functions: 
SetItem()

Theory: 
- it makes a raycast from high above
- it touches a point it gets the position
- it displays the mesh there

*/
public partial class Item : Node3D
{
    private Node3D MeshInstance;

    public void SetItem(string ItemName)
    {
        string MeshPath = ReadItem(ItemName)[0];
        if (string.IsNullOrEmpty(MeshPath))
        {
            return;
        }

        PackedScene MeshScene = GD.Load<PackedScene>(MeshPath);
        if (MeshScene == null)
        {
            return;
        }

        if (MeshInstance != null && IsInstanceValid(MeshInstance))
        {
            MeshInstance.QueueFree();
        }

        MeshInstance = MeshScene.Instantiate<Node3D>();
        AddChild(MeshInstance);
        MeshInstance.Position = Vector3.Zero;
    }

    public string[] ReadItem(string ItemName)
    {
        using var File = FileAccess.Open($"res://assets/items/{ItemName}.json", FileAccess.ModeFlags.Read);
        JsonNode Data = JsonNode.Parse(File.GetAsText());

        string Mesh = (string)Data["mesh"] ?? string.Empty;

        // for now just read and return mesh
        return [Mesh];
    }
}