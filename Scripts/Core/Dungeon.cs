using Godot;
using System;

public partial class Dungeon : Node2D
{
	[Export] public int MapWidth { get; set; } = 40;
	[Export] public int MapHeight { get; set; } = 25;
	[Export] public int TileSize { get; set; } = 32;

	private StaticBody2D _walls;
	private readonly System.Collections.Generic.List<Rect2> _obstacles = new();

	public override void _Ready()
	{
		_walls = GetNode<StaticBody2D>("Walls");

		_walls.CollisionLayer = 1;
		_walls.CollisionMask = 3;

		GenerateObstacles();
		GenerateWalls();

		QueueRedraw();
	}

	private void GenerateObstacles()
	{
		_obstacles.Clear();

		// 中央石墙
		AddObstacle(14, 5, 4, 1);
		AddObstacle(14, 6, 1, 3);
		AddObstacle(17, 6, 1, 3);

		// 左侧石柱
		AddObstacle(6, 5, 1, 1);
		AddObstacle(6, 12, 1, 1);
		AddObstacle(10, 17, 1, 1);

		// 右侧石柱
		AddObstacle(30, 5, 1, 1);
		AddObstacle(34, 11, 1, 1);
		AddObstacle(29, 18, 1, 1);

		// 下方障碍墙
		AddObstacle(14, 19, 5, 1);
		AddObstacle(24, 19, 4, 1);
	}

	private void AddObstacle(int x, int y, int width, int height)
	{
		var rect = new Rect2(
			x * TileSize,
			y * TileSize,
			width * TileSize,
			height * TileSize
		);

		_obstacles.Add(rect);

		var shape = new RectangleShape2D
		{
			Size = rect.Size
		};

		var collision = new CollisionShape2D
		{
			Shape = shape,
			Position = rect.Position + rect.Size / 2
		};

		_walls.AddChild(collision);
	}

	private void GenerateWalls()
	{
		float width = MapWidth * TileSize;
		float height = MapHeight * TileSize;

		CreateWall(
			new Vector2(width / 2, -TileSize / 2f),
			new Vector2(width + TileSize * 2, TileSize)
		);

		CreateWall(
			new Vector2(width / 2, height + TileSize / 2f),
			new Vector2(width + TileSize * 2, TileSize)
		);

		CreateWall(
			new Vector2(-TileSize / 2f, height / 2),
			new Vector2(TileSize, height)
		);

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

		// 地板
		for (int x = 0; x < MapWidth; x++)
		{
			for (int y = 0; y < MapHeight; y++)
			{
				DrawRect(
					new Rect2(
						x * TileSize,
						y * TileSize,
						TileSize - 1,
						TileSize - 1
					),
					new Color(0.27f, 0.27f, 0.30f)
				);
			}
		}

		// 内部障碍物
		foreach (Rect2 obstacle in _obstacles)
		{
			DrawRect(obstacle, new Color(0.12f, 0.12f, 0.15f));
			DrawRect(
				new Rect2(
					obstacle.Position + new Vector2(3, 3),
					obstacle.Size - new Vector2(6, 6)
				),
				new Color(0.32f, 0.30f, 0.29f)
			);
		}

		// 外围墙壁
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
