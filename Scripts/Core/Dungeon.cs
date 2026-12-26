using Godot;
using System;

public partial class Dungeon : Node2D
{
   	[Export] public int MapWidth { get; set; } = 40;
	[Export] public int MapHeight { get; set; } = 25;
	[Export] public int TileSize { get; set; } = 32;

	private StaticBody2D _walls;

	public override void _Ready()
	{
		_walls = GetNode<StaticBody2D>("Walls");

		// 墙壁位于第1层，同时检测玩家和敌人
		_walls.CollisionLayer = 1;
		_walls.CollisionMask = 3;

		GenerateWalls();
		QueueRedraw();
	}

	private void GenerateWalls()
	{
		float width = MapWidth * TileSize;
		float height = MapHeight * TileSize;

		// 上墙
		CreateWall(
			new Vector2(width / 2, -TileSize / 2f),
			new Vector2(width + TileSize * 2, TileSize)
		);

		// 下墙
		CreateWall(
			new Vector2(width / 2, height + TileSize / 2f),
			new Vector2(width + TileSize * 2, TileSize)
		);

		// 左墙
		CreateWall(
			new Vector2(-TileSize / 2f, height / 2),
			new Vector2(TileSize, height)
		);

		// 右墙
		CreateWall(
			new Vector2(width + TileSize / 2f, height / 2),
			new Vector2(TileSize, height)
		);
	}

	private void CreateWall(Vector2 position, Vector2 size)
	{
		var shape = new RectangleShape2D
		{
			Size = size
		};

		var collision = new CollisionShape2D
		{
			Shape = shape,
			Position = position
		};

		_walls.AddChild(collision);
	}

	public override void _Draw()
	{
		float width = MapWidth * TileSize;
		float height = MapHeight * TileSize;

		// 绘制地板
		for (int x = 0; x < MapWidth; x++)
		{
			for (int y = 0; y < MapHeight; y++)
			{
				Rect2 tile = new Rect2(
					x * TileSize,
					y * TileSize,
					TileSize - 1,
					TileSize - 1
				);

				DrawRect(
					tile,
					new Color(0.27f, 0.27f, 0.30f)
				);
			}
		}

		// 绘制四周墙壁
		Color wallColor = new Color(0.12f, 0.12f, 0.15f);

		DrawRect(
			new Rect2(-TileSize, -TileSize, width + TileSize * 2, TileSize),
			wallColor
		);

		DrawRect(
			new Rect2(-TileSize, height, width + TileSize * 2, TileSize),
			wallColor
		);

		DrawRect(
			new Rect2(-TileSize, 0, TileSize, height),
			wallColor
		);

		DrawRect(
			new Rect2(width, 0, TileSize, height),
			wallColor
		);
	}
}
