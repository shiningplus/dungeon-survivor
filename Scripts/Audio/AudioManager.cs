
using Godot;
using System.Collections.Generic;

public partial class AudioManager : Node
{
	private static AudioManager _instance;

	public static AudioManager Instance => _instance;

	private readonly Dictionary<string, AudioStream> _sounds = new();

	public override void _Ready()
	{
		if (_instance != null && _instance != this)
		{
			QueueFree();
			return;
		}

		_instance = this;

		// 预加载游戏音效
		LoadSound("Attack", "res://Assets/Audio/attack.mp3");
		LoadSound("PlayHurted", "res://Assets/Audio/play_hurted.mp3");

		GD.Print("AudioManager initialized.");
	}

	public void LoadSound(string soundName, string path)
	{
		AudioStream audio = GD.Load<AudioStream>(path);

		if (audio == null)
		{
			GD.PushWarning($"Failed to load sound: {path}");
			return;
		}

		_sounds[soundName] = audio;
	}

	public void PlaySound(
		string soundName,
		Vector2 position,
		float volumeDb = -5f,
		float pitch = 1.0f)
	{
		if (!_sounds.TryGetValue(soundName, out AudioStream audio))
		{
			GD.PushWarning($"Sound not found: {soundName}");
			return;
		}

		AudioStreamPlayer2D player = new AudioStreamPlayer2D();

		player.Stream = audio;
		player.GlobalPosition = position;
		player.VolumeDb = volumeDb;
		player.PitchScale = pitch;
		player.MaxDistance = 500f;

		GetTree().CurrentScene.AddChild(player);

		player.Finished += player.QueueFree;
		player.Play();
	}

	public void PlaySound(string soundName)
	{
		PlaySound(soundName, Vector2.Zero);
	}
}
