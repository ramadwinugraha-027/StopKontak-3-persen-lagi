using Godot;

public partial class Opening : Control
{
	[Export] public Texture2D[] DaftarGambar = System.Array.Empty<Texture2D>();
	[Export] public string SceneTujuan = "res://scenes/Main.tscn";

	private TextureRect _gambarPanel;
	private int _halamanSekarang = 0;
	private bool _sedangTransisi = false;

	public override void _Ready()
	{
		_gambarPanel = GetNode<TextureRect>("GambarPanel");

		if (DaftarGambar.Length == 0)
		{
			MasukKeGame();
			return;
		}

		TampilkanPanel(0, langsung: true);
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
		if (_sedangTransisi)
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
			tweenMasuk.TweenProperty(_gambarPanel, "modulate:a", 1f, 0.35f);
			return;
		}

		_sedangTransisi = true;
		Tween tween = CreateTween();
		tween.TweenProperty(_gambarPanel, "modulate:a", 0f, 0.2f);
		tween.TweenCallback(Callable.From(() => _gambarPanel.Texture = DaftarGambar[_halamanSekarang]));
		tween.TweenProperty(_gambarPanel, "modulate:a", 1f, 0.25f);
		tween.TweenCallback(Callable.From(() => _sedangTransisi = false));
	}

	private void MasukKeGame()
	{
		if (_sedangTransisi)
			return;

		_sedangTransisi = true;
		Tween tweenKeluar = CreateTween();
		tweenKeluar.TweenProperty(this, "modulate:a", 0f, 0.25f);
		tweenKeluar.TweenCallback(Callable.From(() => GetTree().ChangeSceneToFile(SceneTujuan)));
	}
}
