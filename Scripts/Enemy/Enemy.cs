
using Godot;

public partial class Enemy : CharacterBody2D
{
	[Export]
	public float MoveSpeed { get; set; } = 80f;

	[Export]
	public int MaxHealth { get; set; } = 30;

	[Export]
	public int AttackDamage { get; set; } = 1;

	[Export]
	public float AttackRange { get; set; } = 32f;

	[Export]
	public float PathUpdateInterval { get; set; } = 0.3f;

	// =========================
	// 敌人 AI 状态
	// =========================

	private enum EnemyState
	{
		Patrol,
		Chase
	}

	private EnemyState _currentState = EnemyState.Patrol;

	// 玩家进入这个距离后，怪物开始追击
	[Export]
	public float DetectionRange { get; set; } = 180f;

	// 玩家超过这个距离后，怪物放弃追击
	[Export]
	public float LoseInterestRange { get; set; } = 240f;

	// 巡逻范围
	[Export]
	public float PatrolRange { get; set; } = 100f;

	// 巡逻速度比例
	[Export]
	public float PatrolSpeedMultiplier { get; set; } = 0.5f;

	// 每次巡逻停顿时间
	[Export]
	public float PatrolWaitTime { get; set; } = 2f;

	private Vector2 _patrolCenter;
	private Vector2 _patrolTarget;

	private float _patrolMoveTimer = 0f;
	private float _patrolPauseTimer = 0f;

	private bool _patrolIsMoving = false;

	// =========================
	// 原有变量
	// =========================

	private int _health;

	private Node2D _player;
	private Dungeon _dungeon;
	private Timer _attackCooldown;

	private Sprite2D _sprite;
	private int _facingRow = 0;

	private float _animationTime = 0f;

	private Vector2[] _path = System.Array.Empty<Vector2>();
	private int _pathIndex = 0;
	private float _pathTimer = 0f;

	private bool _isDead = false;
	private Tween _hitTween;

	// =========================
	// 初始化
	// =========================

	public override void _Ready()
	{
		_health = MaxHealth;

		// 记录怪物出生位置，作为巡逻中心
		_patrolCenter = GlobalPosition;
		_patrolTarget = GlobalPosition;

		_player = GetTree()
			.GetFirstNodeInGroup("player") as Node2D;

		_dungeon = GetTree()
			.GetFirstNodeInGroup("dungeon") as Dungeon;

		_attackCooldown = GetNode<Timer>("AttackCooldown");

		_sprite = GetNode<Sprite2D>("Sprite2D");

		_attackCooldown.WaitTime = 1.0;
		_attackCooldown.OneShot = true;
	}

	// =========================
	// AI 主逻辑
	// =========================

	public override void _PhysicsProcess(double delta)
	{
		if (_isDead)
			return;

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

		// =========================
		// 判断是否切换 AI 状态
		// =========================

		// 玩家进入警戒范围，开始追击
		if (_currentState == EnemyState.Patrol &&
			distance <= DetectionRange)
		{
			_currentState = EnemyState.Chase;

			// 立即重新计算玩家路径
			_pathTimer = 0f;

			// 停止当前巡逻
			_patrolIsMoving = false;
		}
		// 玩家离开范围，恢复巡逻
		else if (_currentState == EnemyState.Chase &&
				 distance > LoseInterestRange)
		{
			_currentState = EnemyState.Patrol;

			// 清除旧追击路线
			_path = System.Array.Empty<Vector2>();
			_pathIndex = 0;
			_pathTimer = 0f;

			_patrolIsMoving = false;
			_patrolPauseTimer = 0f;
		}

		// =========================
		// 巡逻状态
		// =========================

		if (_currentState == EnemyState.Patrol)
		{
			Patrol((float)delta);
			return;
		}

		// =========================
		// 追击状态：进入攻击范围
		// =========================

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

		// =========================
		// 原有 AStarGrid2D 寻路逻辑
		// =========================

		_pathTimer -= (float)delta;

		if (_pathTimer <= 0f)
		{
			UpdatePath();
			_pathTimer = PathUpdateInterval;
		}

		FollowPath();

		MoveAndSlide();
	}

	// =========================
	// 巡逻逻辑
	// =========================

	private void Patrol(float delta)
	{
		return;

		if (_patrolIsMoving)
		{
			_patrolMoveTimer -= delta;

			// 到达目标，或者移动时间耗尽
			if (GlobalPosition.DistanceTo(_patrolTarget) < 10f ||
				_patrolMoveTimer <= 0f)
			{
				_patrolIsMoving = false;
				_patrolPauseTimer = PatrolWaitTime;

				Velocity = Vector2.Zero;
				MoveAndSlide();

				return;
			}

			Vector2 direction = GlobalPosition.DirectionTo(
				_patrolTarget
			);

			Velocity = direction *
				MoveSpeed * PatrolSpeedMultiplier;

			MoveAndSlide();

			return;
		}

		// 暂停等待
		Velocity = Vector2.Zero;
		MoveAndSlide();

		_patrolPauseTimer -= delta;

		if (_patrolPauseTimer > 0f)
			return;

		// 随机选择下一个巡逻位置
		float angle = GD.Randf() * Mathf.Tau ;
		float distance = GD.Randf() * PatrolRange;

		Vector2 offset = new Vector2(
			Mathf.Cos(angle),
			Mathf.Sin(angle)
		) * distance;
		
		
		
		_patrolTarget = _patrolCenter + offset;

		// 最多移动 3 秒，防止一直卡在墙边
		_patrolMoveTimer = 3f;

		_patrolIsMoving = true;
	}
	
	

	// =========================
	// 怪物动画
	// =========================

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

	// =========================
	// AStarGrid2D 寻路
	// =========================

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

	// =========================
	// 受到伤害
	// =========================

	public void TakeDamage(int damage)
	{
		if (_isDead)
			return;

		_health -= damage;
		_health = Mathf.Max(0, _health);

		GD.Print("Enemy HP: ", _health);

		// 显示伤害数字
		ShowDamageNumber(damage);

		// 受伤闪红
		if (_hitTween != null && _hitTween.IsRunning())
			_hitTween.Kill();

		Modulate = Colors.Red;

		_hitTween = CreateTween();

		_hitTween.TweenProperty(
			this,
			"modulate",
			Colors.White,
			0.15f
		);

		if (_health <= 0)
		{
			Die();
		}
	}

	// =========================
	// 显示伤害数字
	// =========================

	private void ShowDamageNumber(int damage)
	{
		Label damageLabel = new Label();

		damageLabel.Text = damage.ToString();
		damageLabel.Position = new Vector2(-20, -45);
		damageLabel.Size = new Vector2(40, 30);

		damageLabel.HorizontalAlignment =
			HorizontalAlignment.Center;

		damageLabel.VerticalAlignment =
			VerticalAlignment.Center;

		damageLabel.AddThemeFontSizeOverride(
			"font_size", 20
		);

		damageLabel.AddThemeColorOverride(
			"font_color", Colors.Yellow
		);

		damageLabel.AddThemeColorOverride(
			"font_outline_color", Colors.Black
		);

		damageLabel.AddThemeConstantOverride(
			"outline_size", 4
		);

		AddChild(damageLabel);

		Tween tween = CreateTween();

		tween.SetParallel(true);

		tween.TweenProperty(
			damageLabel,
			"position",
			new Vector2(-20, -80),
			0.6f
		);

		tween.TweenProperty(
			damageLabel,
			"modulate:a",
			0.0f,
			0.6f
		);

		tween.Chain().TweenCallback(
			Callable.From(() => damageLabel.QueueFree())
		);
	}

	// =========================
	// 死亡
	// =========================

	private void Die()
	{
		if (_isDead)
			return;

		_isDead = true;

		GD.Print("Enemy defeated!");

		// 停止移动和动画
		Velocity = Vector2.Zero;

		SetPhysicsProcess(false);
		SetProcess(false);

		// 死亡动画：缩小并淡出
		Tween deathTween = CreateTween();

		deathTween.SetParallel(true);

		deathTween.TweenProperty(
			this,
			"scale",
			Vector2.Zero,
			0.3f
		);

		deathTween.TweenProperty(
			this,
			"modulate:a",
			0.0f,
			0.3f
		);

		deathTween.Chain().TweenCallback(
			Callable.From(() => QueueFree())
		);
	}
}
