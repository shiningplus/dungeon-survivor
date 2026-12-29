
using Godot;

public partial class Player : CharacterBody2D
{
	[Export]
	public float MoveSpeed { get; set; } = 200f;

	[Export]
	public int MaxHealth { get; set; } = 10;

	[Export]
	public int AttackDamage { get; set; } = 10;
	

	private int _health;

	private Area2D _attackArea;
	private Timer _damageCooldown;
	private Label _healthLabel;
	private Sprite2D _sprite;

	// 当前朝向：0下，1左，2右，3上
	private int _facingRow = 0;
	private float _animationTime = 0f;

	private bool _isInvincible = false;
	private bool _isDead = false;
	
	[Export]
	public float AttackCooldownTime { get; set; } = 0.4f;
	
	//增加剑气效果
	[Export]
	public float AttackRange { get; set; } = 65f;

	private float _attackTimer = 0f;
	private bool _isAttacking = false;
	private float _attackAnimationTime = 0f;

	private Vector2 _facingDirection = Vector2.Down;

	private AudioStreamPlayer2D _attackSound;

	public override void _Ready()
	{
		AddToGroup("player");

		_health = MaxHealth;
		_attackArea = GetNode<Area2D>("AttackArea");
		_damageCooldown = GetNode<Timer>("DamageCooldown");
		_healthLabel = GetNode<Label>("HUD/HealthLabel");
		_sprite = GetNode<Sprite2D>("Sprite2D");

		_damageCooldown.WaitTime = 1.0;
		_damageCooldown.OneShot = true;
		_damageCooldown.Timeout += OnDamageCooldownTimeout;
		
	 	
		AddSoundEffect();
		UpdateHealthUI();
	}

	private void AddSoundEffect()
	{
		AudioStream  attackAudio = GD.Load<AudioStream>(
	        "res://Assets/Audio/attack.mp3"
		);
		_attackSound = new AudioStreamPlayer2D();
		_attackSound.Name = "AttackSound";
		_attackSound.Stream = attackAudio;
		_attackSound.VolumeDb = -5f;
		_attackSound.PitchScale = 1.0f;
		_attackSound.MaxDistance = 500f;
		AddChild(_attackSound);
		
	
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
		if (direction != Vector2.Zero)
		{
			_facingDirection = direction.Normalized();
		}

		_attackTimer = Mathf.Max(
			0f,
			_attackTimer - (float)delta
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
		
		UpdateAttackAnimation(delta);

		if (!_isAttacking)
		{
			_sprite.Rotation = 0f;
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
	private async void Attack()
	{
		if (_isDead || _attackTimer > 0f || _isAttacking)
			return;

		_attackTimer = AttackCooldownTime;
		_isAttacking = true;
		_attackAnimationTime = 0f;

		_attackArea.Position =
			_facingDirection * AttackRange * 0.55f;

		if (_attackSound != null)
		{
			_attackSound.PitchScale =
				(float)GD.RandRange(0.95, 1.05);
			_attackSound.Play();
		}
		ShowSwordEffect();

		await ToSignal(
			GetTree(),
			SceneTree.SignalName.PhysicsFrame
		);

		if (!IsInsideTree() || _isDead)
			return;
		var bodies = _attackArea.GetOverlappingBodies();

		foreach (Node2D body in bodies)
		{
			if (body is Enemy enemy)
			{
				enemy.TakeDamage(AttackDamage);
			}
		}
	
		// 保持攻击动作约 0.18 秒
		await ToSignal(
			GetTree().CreateTimer(0.18),
			SceneTreeTimer.SignalName.Timeout
		);

		if (IsInsideTree())
		{
			_isAttacking = false;
			_sprite.Rotation = 0f;
		}
	}
	
	private void ShowSwordEffect()
	{
		Line2D swordEffect = new Line2D();

		swordEffect.Width = 3f;
		swordEffect.DefaultColor = new Color(0.6f, 0.9f, 1f, 1f);
		swordEffect.ZIndex = 10;

		// 根据角色朝向计算剑气弧线
		float centerAngle = Mathf.Atan2(
			_facingDirection.Y,
			_facingDirection.X
		);

		float arcSize = 1.0f;
		float radius = AttackRange * 0.55f;

		int pointCount = 9;

		for (int i = 0; i < pointCount; i++)
		{
			float t = (float)i / (pointCount - 1);

			float angle =
				centerAngle - arcSize / 2f + t * arcSize;

			Vector2 point = new Vector2(
				Mathf.Cos(angle),
				Mathf.Sin(angle)
			) * radius;

			swordEffect.AddPoint(point);
		}

		AddChild(swordEffect);

		// 剑气快速淡出
		Tween tween = CreateTween();

		tween.TweenProperty(
			swordEffect,
			"modulate:a",
			0f,
			0.18f
		);

		tween.TweenCallback(
			Callable.From(() => swordEffect.QueueFree())
		);
	}

	private void UpdateAttackAnimation(double delta)
	{
		if (!_isAttacking)
			return;

		_attackAnimationTime += (float)delta;

		// 攻击时角色轻微前倾
		float amount = Mathf.Sin(
			_attackAnimationTime * 18f
		) * 0.08f;

		_sprite.Rotation = amount;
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
	
	//玩家回复生命
	public void Heal(int amount)
	{
		if (_isDead)
			return;

		_health += amount;

		// 生命值不能超过最大值
		_health = Mathf.Min(_health, MaxHealth);

		UpdateHealthUI();

		GD.Print($"Player healed. HP: {_health}/{MaxHealth}");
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
