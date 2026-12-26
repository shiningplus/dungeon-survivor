
using Godot;

public partial class Player : CharacterBody2D
{
	[Export]
	public float MoveSpeed { get; set; } = 200f;

	[Export]
	public int MaxHealth { get; set; } = 10;

	[Export]
	public int AttackDamage { get; set; } = 1;

	private int _health;

	private Area2D _attackArea;
	private Timer _damageCooldown;
	private Label _healthLabel;
	private Sprite2D _sprite;

	//private Vector2 _spriteBasePosition;
	// 当前朝向：0下，1左，2右，3上
	private int _facingRow = 0;
	private float _animationTime = 0f;

	private bool _isInvincible = false;
	private bool _isDead = false;

	public override void _Ready()
	{
		AddToGroup("player");

		_health = MaxHealth;

		_attackArea = GetNode<Area2D>("AttackArea");
		_damageCooldown = GetNode<Timer>("DamageCooldown");
		_healthLabel = GetNode<Label>("HUD/HealthLabel");

		_sprite = GetNode<Sprite2D>("Sprite2D");
		//_spriteBasePosition = _sprite.Position;

		_damageCooldown.WaitTime = 1.0;
		_damageCooldown.OneShot = true;
		_damageCooldown.Timeout += OnDamageCooldownTimeout;

		UpdateHealthUI();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_isDead)
			return;

		Vector2 direction = Input.GetVector(
			"ui_left",
			"ui_right",
			"ui_up",
            "ui_down"
		);

		Velocity = direction * MoveSpeed;

		MoveAndSlide();
	}

	// 角色动画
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

			int frame = (int)(_animationTime * 8f) % 4;

			_sprite.Frame = _facingRow * 4 + frame;
		}
		else
		{
			// 停止时显示当前方向的第一帧
			_animationTime = 0f;

			_sprite.Frame = _facingRow * 4;
		}
	}
	
	public override void _UnhandledInput(InputEvent @event)
	{
		if (_isDead)
			return;

		if (@event is InputEventKey key &&
			key.Pressed &&
			!key.Echo &&
			key.Keycode == Key.Space)
		{
			Attack();
		}
	}

	// 玩家攻击
	private void Attack()
	{
		var bodies = _attackArea.GetOverlappingBodies();

		foreach (Node2D body in bodies)
		{
			if (body is Enemy enemy)
			{
				enemy.TakeDamage(AttackDamage);
			}
		}

		GD.Print("Player Attack!");
	}

	// 玩家受到伤害
	public void TakeDamage(int damage)
	{
		if (_isDead || _isInvincible)
			return;

		_health -= damage;
		_health = Mathf.Max(0, _health);

		GD.Print("Player HP: ", _health);

		UpdateHealthUI();

		if (_health <= 0)
		{
			Die();
			return;
		}

		_isInvincible = true;
		_damageCooldown.Start();

		Modulate = Colors.Red;
	}

	// 无敌时间结束
	private void OnDamageCooldownTimeout()
	{
		_isInvincible = false;
		Modulate = Colors.White;
	}

	// 更新生命值界面
	private void UpdateHealthUI()
	{
		if (_healthLabel != null)
		{
			_healthLabel.Text =
				$"HP: {_health} / {MaxHealth}";
		}
	}

	// 玩家死亡
	private void Die()
	{
		_isDead = true;

		Velocity = Vector2.Zero;

		GD.Print("Player Dead!");

		_healthLabel.Text = "GAME OVER";

		SetPhysicsProcess(false);
		SetProcessUnhandledInput(false);
	}
}
