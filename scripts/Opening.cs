using Godot;

public partial class Opening : Control
{
	[Export] public Texture2D[] DaftarGambar = System.Array.Empty<Texture2D>();
	[Export] public string SceneTujuan = "res://scenes/Main.tscn";

	private TextureRect _gambarPanel;
	private Label _labelMuat;
	private int _halamanSekarang = 0;
	private bool _sedangTransisi = false;
	private bool _menungguLoad = false;
	private bool _preloadDimulai = false;

	public override void _Ready()
	{
		_gambarPanel = GetNode<TextureRect>("GambarPanel");
		_labelMuat = GetNodeOrNull<Label>("LabelMuat");

		// Muat Main.tscn di background sejak opening dimulai agar tidak macet saat pindah scene
		if (!string.IsNullOrEmpty(SceneTujuan))
		{
			Error err = ResourceLoader.LoadThreadedRequest(SceneTujuan, useSubThreads: false);
			_preloadDimulai = err == Error.Ok;
		}

		if (DaftarGambar.Length == 0)
		{
			MasukKeGame();
			return;
		}

		TampilkanPanel(0, langsung: true);
	}

	public override void _Process(double delta)
	{
		if (!_menungguLoad)
			return;

		CobaPindahKeGame();
	}

	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("jump"))
		{
			GetViewport().SetInputAsHandled();
			LanjutKePanelBerikutnya();
		}
	}

	private void LanjutKePanelBerikutnya()
	{
		if (_sedangTransisi || _menungguLoad)
			return;

		int berikutnya = _halamanSekarang + 1;
		if (berikutnya >= DaftarGambar.Length)
		{
			MasukKeGame();
			return;
		}

		TampilkanPanel(berikutnya, langsung: false);
	}

	private void TampilkanPanel(int indeks, bool langsung)
	{
		_halamanSekarang = indeks;

		if (langsung)
		{
			_gambarPanel.Texture = DaftarGambar[_halamanSekarang];
			_gambarPanel.Modulate = new Color(1f, 1f, 1f, 0f);
			Tween tweenMasuk = CreateTween();
			tweenMasuk.TweenProperty(_gambarPanel, "modulate:a", 1f, 0.25f);
			return;
		}

		_sedangTransisi = true;
		Tween tween = CreateTween();
		tween.TweenProperty(_gambarPanel, "modulate:a", 0f, 0.14f);
		tween.TweenCallback(Callable.From(() => _gambarPanel.Texture = DaftarGambar[_halamanSekarang]));
		tween.TweenProperty(_gambarPanel, "modulate:a", 1f, 0.18f);
		tween.TweenCallback(Callable.From(() => _sedangTransisi = false));
	}

	private void MasukKeGame()
	{
		if (_sedangTransisi || _menungguLoad)
			return;

		_sedangTransisi = true;
		Tween tweenKeluar = CreateTween();
		tweenKeluar.TweenProperty(_gambarPanel, "modulate:a", 0f, 0.12f);
		tweenKeluar.TweenCallback(Callable.From(() =>
		{
			_menungguLoad = true;
			if (_labelMuat != null && _preloadDimulai &&
				ResourceLoader.LoadThreadedGetStatus(SceneTujuan) == ResourceLoader.ThreadLoadStatus.InProgress)
			{
				_labelMuat.Visible = true;
			}
			CobaPindahKeGame();
		}));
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
