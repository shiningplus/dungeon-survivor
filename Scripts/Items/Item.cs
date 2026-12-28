using Godot;
using System;

public partial class Item : Area2D
{
	public enum ItemType
	{
		HealthPotion,
		ExperienceGem,
		StrengthPotion,
		SpeedPotion
	}

	[Export]
	public ItemType Type { get; set; } = ItemType.HealthPotion;

	[Export]
	public int Amount { get; set; } = 3;
	
	//是否已经拾取
	private bool _collected = false;

	public override void _Ready()
	{
		BodyEntered += OnBodyEntered;

		Monitoring = true;
		QueueRedraw();
	}

	private void OnBodyEntered(Node2D body)
	{
		if (_collected)
			return;

		if (body is not Player player)
			return;

		switch (Type)
		{
			case ItemType.HealthPotion:
				player.Heal(Amount);
				GD.Print($"Picked up Health Potion: +{Amount} HP");
				break;

			case ItemType.ExperienceGem:
				GD.Print($"Picked up Experience Gem: +{Amount} EXP");
				break;

			case ItemType.StrengthPotion:
				GD.Print("Picked up Strength Potion");
				break;

			case ItemType.SpeedPotion:
				GD.Print("Picked up Speed Potion");
				break;
		}

		_collected = true;
		QueueFree();
	}

	public override void _Draw()
	{
		Color itemColor = Type switch
		{
			ItemType.HealthPotion => Colors.Red,
			ItemType.ExperienceGem => Colors.Cyan,
			ItemType.StrengthPotion => Colors.Orange,
			ItemType.SpeedPotion => Colors.LimeGreen,
			_ => Colors.White
		};

		// 道具主体
		DrawCircle(Vector2.Zero, 13f, itemColor);

		// 白色十字标记
		DrawLine(
			new Vector2(-5, 0),
			new Vector2(5, 0),
			Colors.White,
			3f
		);

		DrawLine(
			new Vector2(0, -5),
			new Vector2(0, 5),
			Colors.White,
			3f
		);
	}
}
