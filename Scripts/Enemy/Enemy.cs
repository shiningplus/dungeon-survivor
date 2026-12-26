using Godot;

public partial class Enemy : CharacterBody2D
{

	[Export]
	public float MoveSpeed { get; set; } = 80f;

	[Export]
	public int MaxHealth { get; set; } = 3;

	[Export]
	public int AttackDamage { get; set; } = 1;

	[Export]
	public float AttackRange { get; set; } = 32f;
	
	private int _health;

	private Node2D _player;
	
	private Timer _attackCooldown;
	
	public override void _Ready()
	{
		_health = MaxHealth;

		// 寻找玩家
		   _player = GetTree()
			.GetFirstNodeInGroup("player") as Node2D;

		_attackCooldown =
			GetNode<Timer>("AttackCooldown");

		_attackCooldown.WaitTime = 1.0;
		_attackCooldown.OneShot = true;
	
	}

	public override void _PhysicsProcess(double delta)
	{
			_player = GetTree().GetFirstNodeInGroup("player")
			as Node2D;
		if (_player == null || !IsInstanceValid(_player))
		{
			Velocity = Vector2.Zero;
			return;
		}

		float distance =
			GlobalPosition.DistanceTo(_player.GlobalPosition);
		if (distance > AttackRange)
		{
			// 朝玩家移动
			Vector2 direction =
				GlobalPosition.DirectionTo(_player.GlobalPosition);

			Velocity = direction * MoveSpeed;
		}
		else
		{
			Velocity = Vector2.Zero;

			// 攻击冷却结束后才能再次攻击
			if (_attackCooldown.IsStopped())
			{
				if (_player is Player player)
				{
					player.TakeDamage(AttackDamage);
					_attackCooldown.Start();
				}
			}
		}
		MoveAndSlide();
	}

	// 受到伤害
	public void TakeDamage(int damage)
	{
		_health -= damage;

		GD.Print("Enemy HP: ", _health);

		if (_health <= 0)
		{
			Die();
		}
	}

	// 敌人死亡
	private void Die()
	{
		GD.Print("Enemy defeated!");

		QueueFree();
	}

	public override void _Draw()
	{
		DrawCircle(
			Vector2.Zero,
			14f,
			Colors.IndianRed
		);
	}
	
}
