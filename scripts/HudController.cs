using Godot;
public partial class HudController : CanvasLayer
{
	private Label _labelBaterai;
	private Label _labelKritis;
	private ProgressBar _barBaterai;
	private StyleBoxFlat _gayaIsiBar;
	private StyleBoxFlat _gayaPanelBaterai;

	private Label _labelProgres;
	private Label _labelTujuan;

	private bool _sedangKritis = false;
	private float _waktuKedip = 0f;

	// Palet warna hangat senja agar menyatu dengan tema ruangan
	private readonly Color _warnaPanel = new Color(0.11f, 0.10f, 0.13f, 0.80f);
	private readonly Color _warnaGarisNormal = new Color(0.85f, 0.78f, 0.66f, 0.35f);
	private readonly Color _warnaTeksUtama = new Color(0.96f, 0.93f, 0.88f, 1f);
	private readonly Color _warnaTeksRedup = new Color(0.82f, 0.77f, 0.70f, 0.90f);
	private readonly Color _warnaHijau = new Color(0.38f, 0.80f, 0.49f, 1f);
	private readonly Color _warnaKuning = new Color(0.95f, 0.74f, 0.30f, 1f);
	private readonly Color _warnaMerah = new Color(0.92f, 0.30f, 0.28f, 1f);

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		BangunTampilanStatus();
		HubungkanSinyal();
		SinkronkanDataAwal();
	}

	public override void _ExitTree()
	{
		if (GameManager.Instance != null)
		{
			GameManager.Instance.BateraiBerubah -= SaatBateraiBerubah;
			GameManager.Instance.ProgresBerubah -= SaatProgresBerubah;
			GameManager.Instance.PintuPerpustakaanTerbuka -= SaatPintuPerpusTerbuka;
		}
	}

	public override void _Process(double delta)
	{
		// Efek berkedip halus pada panel baterai saat baterai di bawah 1%
		if (_sedangKritis && _labelKritis != null)
		{
			_waktuKedip += (float)delta;
			float alfa = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(_waktuKedip * 5.0f));
			_labelKritis.Modulate = new Color(1f, 1f, 1f, alfa);
			_gayaPanelBaterai.BorderColor = new Color(_warnaMerah.R, _warnaMerah.G, _warnaMerah.B, 0.35f + 0.65f * alfa);
		}
	}

	// Membangun panel baterai (kiri atas) dan panel progres + tujuan (kanan atas)
	private void BangunTampilanStatus()
	{
		Control wadahUtama = new Control();
		wadahUtama.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		wadahUtama.MouseFilter = Control.MouseFilterEnum.Ignore;
		AddChild(wadahUtama);

		// Panel kiri atas: Baterai HP
		PanelContainer panelBaterai = BuatKartu(out _gayaPanelBaterai);
		panelBaterai.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
		panelBaterai.Position = new Vector2(22f, 20f);
		wadahUtama.AddChild(panelBaterai);

		VBoxContainer isiBaterai = new VBoxContainer();
		isiBaterai.AddThemeConstantOverride("separation", 6);
		panelBaterai.AddChild(isiBaterai);

		HBoxContainer barisJudulBaterai = new HBoxContainer();
		barisJudulBaterai.AddThemeConstantOverride("separation", 10);
		isiBaterai.AddChild(barisJudulBaterai);

		Label judulBaterai = BuatLabel("BATERAI HP", 13, _warnaTeksRedup);
		barisJudulBaterai.AddChild(judulBaterai);

		_labelBaterai = BuatLabel("3.0%", 20, _warnaTeksUtama);
		_labelBaterai.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		_labelBaterai.HorizontalAlignment = HorizontalAlignment.Right;
		barisJudulBaterai.AddChild(_labelBaterai);

		_barBaterai = new ProgressBar();
		_barBaterai.MinValue = 0.0;
		_barBaterai.MaxValue = 3.0;
		_barBaterai.Step = 0.01;
		_barBaterai.Value = 3.0;
		_barBaterai.ShowPercentage = false;
		_barBaterai.CustomMinimumSize = new Vector2(220f, 12f);

		StyleBoxFlat latarBar = new StyleBoxFlat();
		latarBar.BgColor = new Color(1f, 1f, 1f, 0.14f);
		latarBar.SetCornerRadiusAll(6);
		_barBaterai.AddThemeStyleboxOverride("background", latarBar);

		_gayaIsiBar = new StyleBoxFlat();
		_gayaIsiBar.BgColor = _warnaHijau;
		_gayaIsiBar.SetCornerRadiusAll(6);
		_barBaterai.AddThemeStyleboxOverride("fill", _gayaIsiBar);
		isiBaterai.AddChild(_barBaterai);

		_labelKritis = BuatLabel("BATERAI KRITIS! Segera cari stopkontak!", 12, _warnaMerah);
		_labelKritis.Visible = false;
		isiBaterai.AddChild(_labelKritis);

		// Panel kanan atas: Progres stopkontak & tujuan permainan
		PanelContainer panelProgres = BuatKartu(out _);
		panelProgres.SetAnchorsPreset(Control.LayoutPreset.TopRight);
		panelProgres.GrowHorizontal = Control.GrowDirection.Begin;
		panelProgres.OffsetLeft = -330f;
		panelProgres.OffsetRight = -22f;
		panelProgres.OffsetTop = 20f;
		wadahUtama.AddChild(panelProgres);

		VBoxContainer isiProgres = new VBoxContainer();
		isiProgres.AddThemeConstantOverride("separation", 5);
		panelProgres.AddChild(isiProgres);

		_labelProgres = BuatLabel("Stopkontak: 0/13", 18, _warnaTeksUtama);
		_labelProgres.HorizontalAlignment = HorizontalAlignment.Right;
		isiProgres.AddChild(_labelProgres);

		_labelTujuan = BuatLabel("Tujuan: Periksa 13 stopkontak di kelas & lorong", 13, _warnaTeksRedup);
		_labelTujuan.HorizontalAlignment = HorizontalAlignment.Right;
		_labelTujuan.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		isiProgres.AddChild(_labelTujuan);
	}

	private PanelContainer BuatKartu(out StyleBoxFlat gaya)
	{
		PanelContainer panel = new PanelContainer();
		panel.MouseFilter = Control.MouseFilterEnum.Ignore;

		gaya = new StyleBoxFlat();
		gaya.BgColor = _warnaPanel;
		gaya.BorderColor = _warnaGarisNormal;
		gaya.SetBorderWidthAll(1);
		gaya.SetCornerRadiusAll(10);
		gaya.ContentMarginLeft = 14;
		gaya.ContentMarginRight = 14;
		gaya.ContentMarginTop = 10;
		gaya.ContentMarginBottom = 10;

		panel.AddThemeStyleboxOverride("panel", gaya);
		return panel;
	}

	private Label BuatLabel(string teks, int ukuran, Color warna)
	{
		Label label = new Label();
		label.Text = teks;
		label.AddThemeFontSizeOverride("font_size", ukuran);
		label.AddThemeColorOverride("font_color", warna);
		return label;
	}

	private void HubungkanSinyal()
	{
		if (GameManager.Instance == null)
			return;

		GameManager.Instance.BateraiBerubah += SaatBateraiBerubah;
		GameManager.Instance.ProgresBerubah += SaatProgresBerubah;
		GameManager.Instance.PintuPerpustakaanTerbuka += SaatPintuPerpusTerbuka;
	}

	private void SinkronkanDataAwal()
	{
		if (GameManager.Instance == null)
			return;

		_barBaterai.MaxValue = GameManager.Instance.BateraiAwal;
		SaatBateraiBerubah(GameManager.Instance.BateraiSekarang, GameManager.Instance.ApakahBateraiKritis);
		SaatProgresBerubah(GameManager.Instance.JumlahStopkontakDiperiksa, GameManager.Instance.TargetStopkontak);

		if (GameManager.Instance.ApakahPintuPerpusTerbuka)
			SaatPintuPerpusTerbuka();
	}

	private void SaatBateraiBerubah(float bateraiSekarang, bool isKritis)
	{
		_labelBaterai.Text = $"{bateraiSekarang:0.0}%";
		_barBaterai.Value = bateraiSekarang;

		// Ganti warna bar sesuai sisa baterai
		if (bateraiSekarang < 1.0f)
		{
			_gayaIsiBar.BgColor = _warnaMerah;
			_labelBaterai.AddThemeColorOverride("font_color", _warnaMerah);
		}
		else if (bateraiSekarang < 1.8f)
		{
			_gayaIsiBar.BgColor = _warnaKuning;
			_labelBaterai.AddThemeColorOverride("font_color", _warnaKuning);
		}
		else
		{
			_gayaIsiBar.BgColor = _warnaHijau;
			_labelBaterai.AddThemeColorOverride("font_color", _warnaTeksUtama);
		}

		_sedangKritis = isKritis;
		_labelKritis.Visible = isKritis || bateraiSekarang <= 0f;

		if (!isKritis && bateraiSekarang > 0f)
		{
			_waktuKedip = 0f;
			_gayaPanelBaterai.BorderColor = _warnaGarisNormal;
		}
	}

	private void SaatProgresBerubah(int jumlahSekarang, int target)
	{
		_labelProgres.Text = $"Stopkontak: {jumlahSekarang}/{target}";

		if (jumlahSekarang < target)
		{
			_labelTujuan.Text = $"Tujuan: Periksa {target} stopkontak di kelas & lorong";
			_labelTujuan.AddThemeColorOverride("font_color", _warnaTeksRedup);
		}
	}

	private void SaatPintuPerpusTerbuka()
	{
		_labelTujuan.Text = "Tujuan: Pintu Perpustakaan terbuka! Cari stopkontak aktif di dalam";
		_labelTujuan.AddThemeColorOverride("font_color", _warnaHijau);
	}
}
