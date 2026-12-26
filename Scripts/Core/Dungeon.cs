using Godot;
using System;
using System.Collections.Generic;

public partial class Dungeon : Node2D
{
	[Export] public int MapWidth { get; set; } = 80;
	[Export] public int MapHeight { get; set; } = 60;
	[Export] public int TileSize { get; set; } = 32;

	[Export] public int ExtraRoomCount { get; set; } = 5;

	private StaticBody2D _walls;

	private bool[,] _walkable;

	private AStarGrid2D _astar;

	private readonly List<Rect2I> _rooms = new();

	private RandomNumberGenerator _rng = new();

	public override void _Ready()
	{
		AddToGroup("dungeon");
		_walls = GetNode<StaticBody2D>("Walls");

		_walls.CollisionLayer = 1;
		_walls.CollisionMask = 3;

		_rng.Randomize();

		GenerateDungeon();

		BuildPathfindingGrid();

		QueueRedraw();
	}

	private void BuildPathfindingGrid()
	{
		_astar = new AStarGrid2D();

		_astar.Region = new Rect2I(
			0, 0,
			MapWidth,
			MapHeight
		);

		_astar.CellSize = new Vector2(
			TileSize,
			TileSize
		);

		_astar.DiagonalMode =
			AStarGrid2D.DiagonalModeEnum.Never;

		_astar.DefaultComputeHeuristic =
			AStarGrid2D.Heuristic.Manhattan;

		_astar.Update();

		for (int x = 0; x < MapWidth; x++)
		{
			for (int y = 0; y < MapHeight; y++)
			{
				if (!_walkable[x, y])
				{
					_astar.SetPointSolid(
						new Vector2I(x, y),
						true
					);
				}
			}
		}
	}

	public Vector2[] GetPath(Vector2 worldStart, Vector2 worldTarget)
	{
		if (_astar == null)
			return new Vector2[0];

		Vector2 localStart = ToLocal(worldStart);
		Vector2 localTarget = ToLocal(worldTarget);

		Vector2I startCell = new Vector2I(
			Mathf.FloorToInt(localStart.X / TileSize),
			Mathf.FloorToInt(localStart.Y / TileSize)
		);

		Vector2I targetCell = new Vector2I(
			Mathf.FloorToInt(localTarget.X / TileSize),
			Mathf.FloorToInt(localTarget.Y / TileSize)
		);

		if (!_astar.IsInBoundsv(startCell) ||
			!_astar.IsInBoundsv(targetCell))
			return new Vector2[0];

		if (_astar.IsPointSolid(startCell) ||
			_astar.IsPointSolid(targetCell))
			return new Vector2[0];

		Godot.Collections.Array<Vector2I> cells = _astar.GetIdPath(
			startCell,
			targetCell
		);

		Vector2[] result = new Vector2[cells.Count];

		for (int i = 0; i < cells.Count; i++)
		{
			Vector2 localPosition = new Vector2(
				cells[i].X * TileSize + TileSize / 2f,
				cells[i].Y * TileSize + TileSize / 2f
			);

			result[i] = ToGlobal(localPosition);
		}

		return result;
	}

	private void GenerateDungeon()
	{
		_walkable = new bool[MapWidth, MapHeight];
		_rooms.Clear();

		// 玩家出生房间
		Rect2I startRoom = new Rect2I(6, 6, 9, 8);

		// 敌人出生房间
		Rect2I enemyRoom = new Rect2I(17, 6, 9, 8);

		CarveRoom(startRoom);
		CarveRoom(enemyRoom);

		ConnectRooms(startRoom, enemyRoom);

		// 随机生成额外房间
		//for (int i = 0; i < ExtraRoomCount; i++)
		int roomCount = 0;
		while(true)
		{
			int width = _rng.RandiRange(5, 9);
			int height = _rng.RandiRange(5, 8);

			int x = _rng.RandiRange(2, MapWidth - width - 2);
			int y = _rng.RandiRange(2, MapHeight - height - 2);

			Rect2I room = new Rect2I(x, y, width, height);

			// 避免房间互相重叠
			if (IsOverlapping(room))
				continue;
			
			CarveRoom(room);

			// 连接到之前的房间
			Rect2I previousRoom = _rooms[_rooms.Count - 2];
			
			ConnectRooms(previousRoom, room);
			roomCount++;
			if (roomCount >= ExtraRoomCount)
				break;
		}

		// 为所有墙壁创建碰撞体
		GenerateWallCollisions();
	}

	//随机返回一个地板格子的中心坐标
	public Vector2 GetRandomWalkablePosition()
	{
		if (_walkable == null)
			return GlobalPosition;

		// 收集所有可以行走的格子
		var positions = new System.Collections.Generic.List<Vector2>();

		for (int x = 0; x < MapWidth; x++)
		{
			for (int y = 0; y < MapHeight; y++)
			{
				if (!_walkable[x, y])
					continue;

				Vector2 localPosition = new Vector2(
					x * TileSize + TileSize / 2f,
					y * TileSize + TileSize / 2f
				);

				positions.Add(ToGlobal(localPosition));
			}
		}

		if (positions.Count == 0)
			return GlobalPosition;

		int index = _rng.RandiRange(0, positions.Count - 1);

		return positions[index];
	}


	private bool IsOverlapping(Rect2I room)
	{
		foreach (Rect2I existing in _rooms)
		{
			Rect2I expanded = new Rect2I(
				existing.Position - new Vector2I(1, 1),
				existing.Size + new Vector2I(2, 2)
			);

			if (expanded.Intersects(room))
				return true;
		}

		return false;
	}

	private void CarveRoom(Rect2I room)
	{
		_rooms.Add(room);

		for (int x = room.Position.X;
			 x < room.End.X;
			 x++)
		{
			for (int y = room.Position.Y;
				 y < room.End.Y;
				 y++)
			{
				if (IsInsideMap(x, y))
					_walkable[x, y] = true;
			}
		}

	}

	private void ConnectRooms(Rect2I roomA, Rect2I roomB)
	{
		Vector2I a = roomA.Position + roomA.Size / 2;
		Vector2I b = roomB.Position + roomB.Size / 2;

		// 先横向连接
		for (int x = Mathf.Min(a.X, b.X);
			 x <= Mathf.Max(a.X, b.X);
			 x++)
		{
			CarveCorridor(x, a.Y);
		}

		// 再纵向连接
		for (int y = Mathf.Min(a.Y, b.Y);
			 y <= Mathf.Max(a.Y, b.Y);
			 y++)
		{
			CarveCorridor(b.X, y);
		}
	}

	private void CarveCorridor(int x, int y)
	{
		// 走廊宽度为2格
		for (int dx = 0; dx < 2; dx++)
		{
			for (int dy = 0; dy < 2; dy++)
			{
				int px = x + dx;
				int py = y + dy;

				if (IsInsideMap(px, py))
					_walkable[px, py] = true;
			}
		}
	}

	private bool IsInsideMap(int x, int y)
	{
		return x >= 0 &&
			   y >= 0 &&
			   x < MapWidth &&
			   y < MapHeight;
	}

	private void GenerateWallCollisions()
	{
		// 清除旧碰撞体
		foreach (Node child in _walls.GetChildren())
		{
			_walls.RemoveChild(child);
			child.QueueFree();
		}

		for (int x = 0; x < MapWidth; x++)
		{
			for (int y = 0; y < MapHeight; y++)
			{
				if (_walkable[x, y])
					continue;

				var shape = new RectangleShape2D
				{
					Size = new Vector2(TileSize, TileSize)
				};

				var collision = new CollisionShape2D
				{
					Shape = shape,
					Position = new Vector2(
						x * TileSize + TileSize / 2f,
						y * TileSize + TileSize / 2f
					)
				};

				_walls.AddChild(collision);
			}
		}

		// 地图外围墙壁
		CreateWall(
			new Vector2(MapWidth * TileSize / 2f, -TileSize / 2f),
			new Vector2(MapWidth * TileSize, TileSize)
		);

		CreateWall(
			new Vector2(MapWidth * TileSize / 2f,
				MapHeight * TileSize + TileSize / 2f),
			new Vector2(MapWidth * TileSize, TileSize)
		);

		CreateWall(
			new Vector2(-TileSize / 2f, MapHeight * TileSize / 2f),
			new Vector2(TileSize, MapHeight * TileSize)
		);

		CreateWall(
			new Vector2(MapWidth * TileSize + TileSize / 2f,
				MapHeight * TileSize / 2f),
			new Vector2(TileSize, MapHeight * TileSize)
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
		if (_walkable == null)
			return;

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

				if (_walkable[x, y])
				{
					DrawRect(
						tile,
						new Color(0.28f, 0.28f, 0.31f)
					);
				}
				else
				{
					DrawRect(
						tile,
						new Color(0.10f, 0.10f, 0.13f)
					);
				}
			}
		}
	}
}
