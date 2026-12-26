using Godot;
using System;

public partial class Dungeon : Node2D
{
 	[Export] 
	public int MapWidth { get; set; } = 40;
	[Export] 
	public int MapHeight { get; set; } = 25;
	[Export] 
	public int TileSize { get; set; } = 32;

	private Node2D _floor;
	private StaticBody2D _walls;

	public override void _Ready()
	{
		_floor = GetNode<Node2D>("Floor");
		_walls = GetNode<StaticBody2D>("Walls");

		GenerateMap();
	}

	private void GenerateMap()
	{
		// 绘制地板
		var floorVisual = new Node2D();
		floorVisual.Name = "FloorVisual";
		_floor.AddChild(floorVisual);

		var floorDrawer = new DungeonFloorDrawer();
		floorVisual.AddChild(floorDrawer);

		// 创建四周墙壁碰撞
		CreateWall(
			new Vector2(MapWidth * TileSize / 2f, -TileSize / 2f),
			new Vector2(MapWidth * TileSize, TileSize)
		);

		CreateWall(
			new Vector2(MapWidth * TileSize / 2f, MapHeight * TileSize + TileSize / 2f),
			new Vector2(MapWidth * TileSize, TileSize)
		);

		CreateWall(
			new Vector2(-TileSize / 2f, MapHeight * TileSize / 2f),
			new Vector2(TileSize, MapHeight * TileSize)
		);

		CreateWall(
			new Vector2(MapWidth * TileSize + TileSize / 2f, MapHeight * TileSize / 2f),
			new Vector2(TileSize, MapHeight * TileSize)
		);
	}

	private void CreateWall(Vector2 position, Vector2 size)
	{
		var shape = new RectangleShape2D();
		shape.Size = size;

		var collision = new CollisionShape2D();
		collision.Shape = shape;
		collision.Position = position;

		_walls.AddChild(collision);
	}

	public override void _Draw()
	{
		// 绘制地图背景
		DrawRect(
			new Rect2(0, 0, MapWidth * TileSize, MapHeight * TileSize),
			new Color(0.16f, 0.16f, 0.19f)
		);
	}
}

public partial class DungeonFloorDrawer : Node2D
{
	public override void _Draw()
	{
		int width = 40;
		int height = 25;
		int tileSize = 32;

		for (int x = 0; x < width; x++)
		{
			for (int y = 0; y < height; y++)
			{
				var rect = new Rect2(
					x * tileSize,
					y * tileSize,
					tileSize - 1,
					tileSize - 1
				);

				DrawRect(rect, new Color(0.25f, 0.25f, 0.29f));
			}
		}
	}
}
