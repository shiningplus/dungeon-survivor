using Godot;
using System;

public partial class Main : Node2D
{
	private Dungeon _dungeon;
	private Player _player;
	private EnemySpawner _enemySpawner;
	private Item _item;

	public override void _Ready()
	{
		_dungeon = GetNode<Dungeon>("Dungeon");
		_player = GetNode<Player>("Player");
		_enemySpawner = GetNode<EnemySpawner>("EnemySpawner");
		_item = GetNode<Item>("Item");
		// 随机设置玩家出生位置
		_player.GlobalPosition = _dungeon.GetRandomWalkablePosition();
		GD.Print("Player spawned at: ", _player.GlobalPosition);
		//随机生成血瓶
		_item.GlobalPosition = _dungeon.GetRandomWalkablePosition();

		// 随机生成敌人
		_enemySpawner.SpawnEnemies();
		
		
		
	}
}
