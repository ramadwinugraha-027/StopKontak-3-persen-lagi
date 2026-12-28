using Godot;

public partial class Opening : Control
{
	[Export] public string SceneTujuan = "res://scenes/Main.tscn";

	private VideoStreamPlayer _videoIntro;
	private Label _labelMuat;
	private Label _labelLewati;
	private bool _sedangPutarVideo = false;
	private bool _menungguLoad = false;
	private bool _preloadDimulai = false;

	public override void _Ready()
	{
		_videoIntro = GetNodeOrNull<VideoStreamPlayer>("VideoIntro");
		_labelMuat = GetNodeOrNull<Label>("LabelMuat");
		_labelLewati = GetNodeOrNull<Label>("LabelLewati");

		// Muat Main.tscn di background sejak video dimulai agar perpindahan scene mulus
		if (!string.IsNullOrEmpty(SceneTujuan))
		{
			Error err = ResourceLoader.LoadThreadedRequest(SceneTujuan, useSubThreads: false);
			_preloadDimulai = err == Error.Ok;
		}

		if (_videoIntro != null && _videoIntro.Stream != null)
		{
			_sedangPutarVideo = true;
			_videoIntro.Finished += MasukKeGame;
			_videoIntro.Play();
			return;
		}

		MasukKeGame();
	}

	public override void _ExitTree()
	{
		if (_videoIntro != null && IsInstanceValid(_videoIntro))
			_videoIntro.Finished -= MasukKeGame;
	}

	public override void _Process(double delta)
	{
		if (_menungguLoad)
			CobaPindahKeGame();
	}

	public override void _Input(InputEvent @event)
	{
		if (_sedangPutarVideo && @event.IsActionPressed("jump"))
		{
			GetViewport().SetInputAsHandled();
			MasukKeGame();
		}
	}

	private void MasukKeGame()
	{
		if (_menungguLoad)
			return;

		_sedangPutarVideo = false;
		if (_videoIntro != null)
		{
			_videoIntro.Stop();
			_videoIntro.Visible = false;
		}

		if (_labelLewati != null)
			_labelLewati.Visible = false;

		_menungguLoad = true;
		if (_labelMuat != null && _preloadDimulai &&
			ResourceLoader.LoadThreadedGetStatus(SceneTujuan) == ResourceLoader.ThreadLoadStatus.InProgress)
		{
			_labelMuat.Visible = true;
		}

		CobaPindahKeGame();
	}

	private void CobaPindahKeGame()
	{
		if (!_preloadDimulai)
		{
			_menungguLoad = false;
			GetTree().ChangeSceneToFile(SceneTujuan);
			return;
		}

		ResourceLoader.ThreadLoadStatus status = ResourceLoader.LoadThreadedGetStatus(SceneTujuan);
		if (status == ResourceLoader.ThreadLoadStatus.InProgress)
			return;

		_menungguLoad = false;
		if (status == ResourceLoader.ThreadLoadStatus.Loaded)
		{
			PackedScene sceneUtama = ResourceLoader.LoadThreadedGet(SceneTujuan) as PackedScene;
			if (sceneUtama != null)
			{
				GetTree().ChangeSceneToPacked(sceneUtama);
				return;
			}
		}

		GetTree().ChangeSceneToFile(SceneTujuan);
	}
}
