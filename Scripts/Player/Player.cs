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

	private bool _isInvincible = false;
	private bool _isDead = false;

	public override void _Ready()
	{
		AddToGroup("player");

		_health = MaxHealth;

		_attackArea = GetNode<Area2D>("AttackArea");
		_damageCooldown = GetNode<Timer>("DamageCooldown");
		_healthLabel = GetNode<Label>("HUD/HealthLabel");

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

		// 开始无敌时间
		_isInvincible = true;
		_damageCooldown.Start();

		// 变红表示受到伤害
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

	public override void _Draw()
	{
		DrawCircle(
			Vector2.Zero,
			16f,
			Colors.CornflowerBlue
		);
	}
	
}
