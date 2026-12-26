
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

	[Export]
	public float PathUpdateInterval { get; set; } = 0.3f;

	private int _health;

	private Node2D _player;
	private Dungeon _dungeon;
	private Timer _attackCooldown;

	private Sprite2D _sprite;
	//private Vector2 _spriteBasePosition;
	private int _facingRow = 0;
	
	private float _animationTime = 0f;

	private Vector2[] _path = System.Array.Empty<Vector2>();
	private int _pathIndex = 0;
	private float _pathTimer = 0f;

	public override void _Ready()
	{
		_health = MaxHealth;

		_player = GetTree()
			.GetFirstNodeInGroup("player") as Node2D;

		_dungeon = GetTree()
			.GetFirstNodeInGroup("dungeon") as Dungeon;

		_attackCooldown = GetNode<Timer>("AttackCooldown");

		_sprite = GetNode<Sprite2D>("Sprite2D");
		//_spriteBasePosition = _sprite.Position;

		_attackCooldown.WaitTime = 1.0;
		_attackCooldown.OneShot = true;
	}

	public override void _PhysicsProcess(double delta)
	{
		_player = GetTree()
			.GetFirstNodeInGroup("player") as Node2D;

		_dungeon = GetTree()
			.GetFirstNodeInGroup("dungeon") as Dungeon;

		if (_player == null ||
			!GodotObject.IsInstanceValid(_player))
		{
			Velocity = Vector2.Zero;
			return;
		}

		if (_dungeon == null ||
			!GodotObject.IsInstanceValid(_dungeon))
		{
			Velocity = Vector2.Zero;
			return;
		}

		float distance = GlobalPosition.DistanceTo(
			_player.GlobalPosition
		);

		// 进入攻击范围
		if (distance <= AttackRange)
		{
			Velocity = Vector2.Zero;

			if (_attackCooldown.IsStopped())
			{
				if (_player is Player player)
				{
					player.TakeDamage(AttackDamage);
					_attackCooldown.Start();
				}
			}

			MoveAndSlide();
			return;
		}

		// 定时重新计算路线
		_pathTimer -= (float)delta;

		if (_pathTimer <= 0f)
		{
			UpdatePath();
			_pathTimer = PathUpdateInterval;
		}

		FollowPath();

		MoveAndSlide();
	}

	// 怪物动画
	public override void _Process(double delta)
	{
		bool isMoving = Velocity.Length() > 5f;

		if (isMoving)
		{
			// 判断移动方向
			if (Mathf.Abs(Velocity.X) > Mathf.Abs(Velocity.Y))
			{
				_facingRow = Velocity.X < 0 ? 1 : 2;
			}
			else
			{
				_facingRow = Velocity.Y < 0 ? 3 : 0;
			}

			// 播放行走动画
			_animationTime += (float)delta;

			int frame = (int)(_animationTime * 7f) % 4;

			_sprite.Frame = _facingRow * 4 + frame;
		}
		else
		{
			_animationTime = 0f;

			_sprite.Frame = _facingRow * 4;
		}
	}

	private void UpdatePath()
	{
		_path = _dungeon.GetPath(
			GlobalPosition,
			_player.GlobalPosition
		);

		_pathIndex = 0;

		// 跳过当前所在的格子
		if (_path.Length > 0 &&
			GlobalPosition.DistanceTo(_path[0]) < 24f)
		{
			_pathIndex = 1;
		}
	}

	private void FollowPath()
	{
		if (_path.Length == 0 ||
			_pathIndex >= _path.Length)
		{
			Velocity = Vector2.Zero;
			return;
		}

		Vector2 target = _path[_pathIndex];

		// 到达当前路径点后前往下一个
		if (GlobalPosition.DistanceTo(target) < 8f)
		{
			_pathIndex++;

			if (_pathIndex >= _path.Length)
			{
				Velocity = Vector2.Zero;
				return;
			}

			target = _path[_pathIndex];
		}

		Vector2 direction = GlobalPosition.DirectionTo(target);

		Velocity = direction * MoveSpeed;
	}

	public void TakeDamage(int damage)
	{
		_health -= damage;
		_health = Mathf.Max(0, _health);

		GD.Print("Enemy HP: ", _health);

		Modulate = Colors.Red;

		if (_health <= 0)
		{
			Die();
		}
		else
		{
			GetTree().CreateTimer(0.15).Timeout += () =>
			{
				if (IsInsideTree())
					Modulate = Colors.White;
			};
		}
	}

	private void Die()
	{
		GD.Print("Enemy defeated!");
		QueueFree();
	}
}
