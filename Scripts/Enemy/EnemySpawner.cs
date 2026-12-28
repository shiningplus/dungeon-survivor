using Godot;
using System;

public partial class EnemySpawner : Node2D
{
	[Export] 
	public PackedScene EnemyScene { get; set; }
	

	[Export]
	public int InitialEnemyCount { get; set; } = 5;

	[Export] 
	public float MinSpawnDistance { get; set; } = 300f;

	private Dungeon _dungeon;
	
	private Player _player;

	private RandomNumberGenerator _rng = new();

	public override void _Ready()
	{
		_rng.Randomize();

		_dungeon = GetTree()
			.GetFirstNodeInGroup("dungeon") as Dungeon;

		_player = GetTree()
			.GetFirstNodeInGroup("player") as Player;
	}

	public void SpawnEnemies()
	{
		if (_dungeon == null || _player == null)
		{
			GD.PushError("EnemySpawner: Dungeon or Player not found.");
			return;
		}

		if (EnemyScene == null)
		{
			GD.PushError("EnemySpawner: EnemyScene is not assigned.");
			return;
		}

		int spawned = 0;
		int attempts = 0;

		// 防止地图过小导致无限循环
		int maxAttempts = InitialEnemyCount * 30;

		while (spawned < InitialEnemyCount &&
			   attempts < maxAttempts)
		{
			attempts++;

			Vector2 position =
				_dungeon.GetRandomWalkablePosition();

			// 与玩家保持一定距离
			float distance = position.DistanceTo(
				_player.GlobalPosition
			);

			if (distance < MinSpawnDistance)
				continue;

			Enemy enemy = EnemyScene.Instantiate<Enemy>();

			GetParent().AddChild(enemy);

			enemy.GlobalPosition = position;

			spawned++;
		}

		GD.Print("Enemies spawned: ", spawned);
	}
}
