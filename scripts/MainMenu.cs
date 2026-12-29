using Godot;
using System.Collections.Generic;

public partial class MainMenu : Control
{
	[Export] public string SceneTujuan = "res://scenes/Opening.tscn";

	private Button _btnMulai;
	private Button _btnKeluar;
	private ColorRect _fadeOverlay;
	private AudioStreamPlayer _sfxHover;
	private AudioStreamPlayer _bgmMenu;

	private readonly Dictionary<Button, Tween> _tweenTombol = new();
	private Tween _tweenTransisi;
	private bool _sedangTransisi = false;

	public override void _Ready()
	{
		GetTree().Paused = false;
		Input.MouseMode = Input.MouseModeEnum.Visible;

		_btnMulai = GetNode<Button>("BgTexture/BtnMulai");
		_btnKeluar = GetNode<Button>("BgTexture/BtnKeluar");
		_fadeOverlay = GetNode<ColorRect>("FadeOverlay");
		_sfxHover = GetNode<AudioStreamPlayer>("SfxHover");
		_bgmMenu = GetNode<AudioStreamPlayer>("BgmMenu");

		if (_bgmMenu.Stream is AudioStreamMP3 mp3)
			mp3.Loop = true;

		HubungkanTombol(_btnMulai, SaatKlikMulai);
		HubungkanTombol(_btnKeluar, SaatKlikKeluar);

		CallDeferred(MethodName.AturPivotTombol);
		JalankanFadeIn();
	}

	public override void _ExitTree()
	{
		if (_tweenTransisi != null && _tweenTransisi.IsValid())
			_tweenTransisi.Kill();

		foreach (Tween t in _tweenTombol.Values)
		{
			if (t != null && t.IsValid())
				t.Kill();
		}
		_tweenTombol.Clear();
	}

	private void HubungkanTombol(Button tombol, System.Action aksiKlik)
	{
		tombol.MouseDefaultCursorShape = CursorShape.PointingHand;
		tombol.Pressed += () => aksiKlik();
		tombol.MouseEntered += () => SaatHoverMasuk(tombol);
		tombol.MouseExited += () => SaatHoverKeluar(tombol);
		tombol.ButtonDown += () => SaatTekanMulai(tombol);
		tombol.ButtonUp += () => SaatTekanLepas(tombol);
	}

	private void AturPivotTombol()
	{
		if (_btnMulai != null)
			_btnMulai.PivotOffset = _btnMulai.Size * 0.5f;
		if (_btnKeluar != null)
			_btnKeluar.PivotOffset = _btnKeluar.Size * 0.5f;
	}

	private void JalankanFadeIn()
	{
		_fadeOverlay.Visible = true;
		_fadeOverlay.Modulate = new Color(1f, 1f, 1f, 1f);

		_tweenTransisi = CreateTween();
		_tweenTransisi.TweenProperty(_fadeOverlay, "modulate:a", 0.0f, 0.5f)
			.SetTrans(Tween.TransitionType.Sine)
			.SetEase(Tween.EaseType.Out);
		_tweenTransisi.TweenCallback(Callable.From(() => _fadeOverlay.Visible = false));
	}

	private void SaatHoverMasuk(Button tombol)
	{
		if (_sedangTransisi)
			return;

		_sfxHover?.Play();
		AnimasiTombol(tombol, new Vector2(1.03f, 1.03f), new Color(1.14f, 1.14f, 1.14f, 1f), 0.14f);
	}

	private void SaatHoverKeluar(Button tombol)
	{
		if (_sedangTransisi)
			return;

		AnimasiTombol(tombol, Vector2.One, Colors.White, 0.14f);
	}

	private void SaatTekanMulai(Button tombol)
	{
		if (_sedangTransisi)
			return;

		tombol.PivotOffset = tombol.Size * 0.5f;
		AnimasiTombol(tombol, new Vector2(0.95f, 0.95f), new Color(1.08f, 1.08f, 1.08f, 1f), 0.07f);
	}

	private void SaatTekanLepas(Button tombol)
	{
		if (_sedangTransisi)
			return;

		bool masihHover = tombol.IsHovered();
		Vector2 skalaTarget = masihHover ? new Vector2(1.03f, 1.03f) : Vector2.One;
		Color warnaTarget = masihHover ? new Color(1.14f, 1.14f, 1.14f, 1f) : Colors.White;
		AnimasiTombol(tombol, skalaTarget, warnaTarget, 0.09f);
	}

	private void AnimasiTombol(Button tombol, Vector2 skalaTarget, Color warnaTarget, float durasi)
	{
		if (_tweenTombol.TryGetValue(tombol, out Tween lama) && lama != null && lama.IsValid())
			lama.Kill();

		tombol.PivotOffset = tombol.Size * 0.5f;
		Tween t = CreateTween();
		t.SetParallel(true);
		t.TweenProperty(tombol, "scale", skalaTarget, durasi)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);
		t.TweenProperty(tombol, "modulate", warnaTarget, durasi)
			.SetTrans(Tween.TransitionType.Quad)
			.SetEase(Tween.EaseType.Out);
		_tweenTombol[tombol] = t;
	}

	private void SaatKlikMulai()
	{
		if (_sedangTransisi)
			return;

		MulaiTransisiKeluar(() =>
		{
			_bgmMenu?.Stop();
			GetTree().ChangeSceneToFile(SceneTujuan);
		}, 0.45f);
	}

	private void SaatKlikKeluar()
	{
		if (_sedangTransisi)
			return;

		MulaiTransisiKeluar(() => GetTree().Quit(), 0.28f);
	}

	private void MulaiTransisiKeluar(System.Action setelahFade, float durasi)
	{
		_sedangTransisi = true;
		_btnMulai.Disabled = true;
		_btnKeluar.Disabled = true;

		if (_tweenTransisi != null && _tweenTransisi.IsValid())
			_tweenTransisi.Kill();

		_fadeOverlay.Visible = true;
		_fadeOverlay.Modulate = new Color(1f, 1f, 1f, 0f);
		_tweenTransisi = CreateTween();
		_tweenTransisi.SetParallel(true);
		_tweenTransisi.TweenProperty(_fadeOverlay, "modulate:a", 1.0f, durasi)
			.SetTrans(Tween.TransitionType.Sine)
			.SetEase(Tween.EaseType.In);
		if (_bgmMenu != null && _bgmMenu.Playing)
		{
			_tweenTransisi.TweenProperty(_bgmMenu, "volume_db", -40.0f, durasi)
				.SetTrans(Tween.TransitionType.Sine)
				.SetEase(Tween.EaseType.In);
		}
		_tweenTransisi.Chain().TweenCallback(Callable.From(setelahFade));
	}
}
