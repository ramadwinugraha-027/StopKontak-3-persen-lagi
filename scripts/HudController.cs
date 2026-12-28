using Godot;
using System.Collections.Generic;

public partial class HudController : CanvasLayer
{
	private Label _labelBaterai;
	private Label _labelWaktu;
	private Label _labelKritis;
	private ProgressBar _barBaterai;
	private StyleBoxFlat _gayaIsiBar;
	private StyleBoxFlat _gayaPanelBaterai;

	private Label _labelProgres;
	private GridContainer _wadahChecklist;
	private readonly Dictionary<string, (string LabelTampil, Label Node)> _checklistArea = new();
	private Label _labelTujuan;

	private static readonly (string Kunci, string Nama)[] _urutanTampilArea =
	{
		("Kelas1", "Kelas 1"),
		("Kelas4", "Kelas 4"),
		("Kelas2", "Kelas 2"),
		("Kelas5", "Kelas 5"),
		("Kelas3", "Aula"),
		("Lorong", "Lorong"),
	};

	private Panel _titikBidik;
	private StyleBoxFlat _gayaTitikBidik;
	private PanelContainer _panelPetunjuk;
	private Label _labelPetunjuk;

	private PanelContainer _panelNotif;
	private StyleBoxFlat _gayaPanelNotif;
	private Label _labelNotif;

	private Control _wadahHudBermain;
	private Control _overlayPause;
	private Control _overlayAkhir;
	private VideoStreamPlayer _videoAkhir;
	private AudioStreamPlayer _bgmAkhir;
	private Label _labelSkipAkhir;
	private PanelContainer _panelAkhir;
	private Label _labelJudulAkhir;
	private Label _labelSubAkhir;

	private InteraksiPlayer _interaksiPlayer;

	private bool _sedangKritis = false;
	private float _waktuKedip = 0f;
	private float _sisaWaktuNotif = 0f;
	private string _teksBateraiTerakhir = "";
	private int _detikWaktuTerakhir = -1;
	private int _tingkatWarnaTerakhir = -1;
	private bool _kritisTerakhir = false;

	// Palet warna hangat senja agar menyatu dengan tema ruangan
	private readonly Color _warnaPanel = new Color(0.11f, 0.10f, 0.13f, 0.80f);
	private readonly Color _warnaGarisNormal = new Color(0.85f, 0.78f, 0.66f, 0.35f);
	private readonly Color _warnaTeksUtama = new Color(0.96f, 0.93f, 0.88f, 1f);
	private readonly Color _warnaTeksRedup = new Color(0.82f, 0.77f, 0.70f, 0.90f);
	private readonly Color _warnaHijau = new Color(0.38f, 0.80f, 0.49f, 1f);
	private readonly Color _warnaKuning = new Color(0.95f, 0.74f, 0.30f, 1f);
	private readonly Color _warnaMerah = new Color(0.92f, 0.30f, 0.28f, 1f);
	private readonly Color _warnaEmas = new Color(0.98f, 0.80f, 0.42f, 1f);

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		BangunTampilanHud();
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
			GameManager.Instance.PesanMuncul -= SaatPesanMuncul;
			GameManager.Instance.StatusPauseBerubah -= SaatStatusPauseBerubah;
			GameManager.Instance.PermainanMenang -= SaatPermainanMenang;
			GameManager.Instance.PermainanKalah -= SaatPermainanKalah;
		}

		if (_videoAkhir != null && IsInstanceValid(_videoAkhir))
			_videoAkhir.Finished -= TampilkanPanelAkhir;

		if (_interaksiPlayer != null && IsInstanceValid(_interaksiPlayer))
			_interaksiPlayer.PetunjukBerubah -= SaatPetunjukBerubah;
	}

	public override void _Input(InputEvent @event)
	{
		if (_overlayAkhir != null && _overlayAkhir.Visible && _panelAkhir != null && !_panelAkhir.Visible && @event.IsActionPressed("jump"))
		{
			GetViewport().SetInputAsHandled();
			_videoAkhir?.Stop();
			TampilkanPanelAkhir();
		}
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		// Efek berkedip halus pada panel baterai saat baterai di bawah 1%
		if (_sedangKritis && _labelKritis != null)
		{
			_waktuKedip += dt;
			float alfa = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(_waktuKedip * 5.0f));
			_labelKritis.Modulate = new Color(1f, 1f, 1f, alfa);
			_gayaPanelBaterai.BorderColor = new Color(_warnaMerah.R, _warnaMerah.G, _warnaMerah.B, 0.35f + 0.65f * alfa);
		}

		// Hitung mundur dan pudarkan kotak notifikasi secara otomatis
		if (_sisaWaktuNotif > 0f && _panelNotif != null)
		{
			_sisaWaktuNotif -= dt;
			if (_sisaWaktuNotif <= 0f)
			{
				_panelNotif.Visible = false;
			}
			else if (_sisaWaktuNotif < 0.6f)
			{
				_panelNotif.Modulate = new Color(1f, 1f, 1f, _sisaWaktuNotif / 0.6f);
			}
			else
			{
				_panelNotif.Modulate = Colors.White;
			}
		}
	}

	// Membangun seluruh elemen HUD dalam game
	private void BangunTampilanHud()
	{
		Control wadahUtama = new Control();
		wadahUtama.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		wadahUtama.MouseFilter = Control.MouseFilterEnum.Ignore;
		AddChild(wadahUtama);

		_wadahHudBermain = new Control();
		_wadahHudBermain.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_wadahHudBermain.MouseFilter = Control.MouseFilterEnum.Ignore;
		wadahUtama.AddChild(_wadahHudBermain);

		BangunPanelBaterai(_wadahHudBermain);
		BangunPanelProgres(_wadahHudBermain);
		BangunCrosshairDanPetunjuk(_wadahHudBermain);
		BangunBannerNotifikasi(_wadahHudBermain);
		BangunOverlayPause(wadahUtama);
		BangunOverlayAkhir(wadahUtama);
	}

	// Panel kiri atas: Baterai Laptop
	private void BangunPanelBaterai(Control wadahUtama)
	{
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

		Label judulBaterai = BuatLabel("BATERAI LAPTOP", 13, _warnaTeksRedup);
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

		_labelWaktu = BuatLabel("Sisa waktu ~ 04:00", 13, _warnaTeksRedup);
		isiBaterai.AddChild(_labelWaktu);

		_labelKritis = BuatLabel("BATERAI KRITIS! Segera cari stopkontak!", 12, _warnaMerah);
		_labelKritis.Visible = false;
		isiBaterai.AddChild(_labelKritis);
	}

	// Panel kanan atas: Progres stopkontak, checklist ruangan, & tujuan permainan
	private void BangunPanelProgres(Control wadahUtama)
	{
		PanelContainer panelProgres = BuatKartu(out _);
		panelProgres.SetAnchorsPreset(Control.LayoutPreset.TopRight);
		panelProgres.GrowHorizontal = Control.GrowDirection.Begin;
		panelProgres.OffsetRight = -22f;
		panelProgres.OffsetTop = 20f;
		wadahUtama.AddChild(panelProgres);

		VBoxContainer isiProgres = new VBoxContainer();
		isiProgres.AddThemeConstantOverride("separation", 6);
		panelProgres.AddChild(isiProgres);

		_labelProgres = BuatLabel("Stopkontak: 0/13", 18, _warnaTeksUtama);
		_labelProgres.HorizontalAlignment = HorizontalAlignment.Right;
		isiProgres.AddChild(_labelProgres);

		_wadahChecklist = new GridContainer();
		_wadahChecklist.Columns = 2;
		_wadahChecklist.AddThemeConstantOverride("h_separation", 16);
		_wadahChecklist.AddThemeConstantOverride("v_separation", 3);
		isiProgres.AddChild(_wadahChecklist);

		foreach (var (kunci, nama) in _urutanTampilArea)
		{
			Label item = BuatLabel($"[ ] {nama} (0/2)", 13, _warnaTeksUtama);
			item.CustomMinimumSize = new Vector2(126f, 0f);
			_wadahChecklist.AddChild(item);
			_checklistArea[kunci] = (nama, item);
		}

		_labelTujuan = BuatLabel("Tujuan: Periksa ruangan yang belum selesai", 13, _warnaTeksRedup);
		_labelTujuan.HorizontalAlignment = HorizontalAlignment.Right;
		isiProgres.AddChild(_labelTujuan);
	}

	// Tengah layar: Titik bidik (crosshair) dan petunjuk tombol E
	private void BangunCrosshairDanPetunjuk(Control wadahUtama)
	{
		CenterContainer wadahTitik = new CenterContainer();
		wadahTitik.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		wadahTitik.MouseFilter = Control.MouseFilterEnum.Ignore;
		wadahUtama.AddChild(wadahTitik);

		_titikBidik = new Panel();
		_titikBidik.CustomMinimumSize = new Vector2(8f, 8f);
		_titikBidik.MouseFilter = Control.MouseFilterEnum.Ignore;

		_gayaTitikBidik = new StyleBoxFlat();
		_gayaTitikBidik.BgColor = new Color(1f, 1f, 1f, 0.90f);
		_gayaTitikBidik.BorderColor = new Color(0f, 0f, 0f, 0.65f);
		_gayaTitikBidik.SetBorderWidthAll(1);
		_gayaTitikBidik.SetCornerRadiusAll(8);
		_titikBidik.AddThemeStyleboxOverride("panel", _gayaTitikBidik);
		wadahTitik.AddChild(_titikBidik);

		CenterContainer wadahPetunjuk = new CenterContainer();
		wadahPetunjuk.AnchorLeft = 0f;
		wadahPetunjuk.AnchorRight = 1f;
		wadahPetunjuk.AnchorTop = 0.5f;
		wadahPetunjuk.AnchorBottom = 0.5f;
		wadahPetunjuk.OffsetTop = 20f;
		wadahPetunjuk.OffsetBottom = 66f;
		wadahPetunjuk.MouseFilter = Control.MouseFilterEnum.Ignore;
		wadahUtama.AddChild(wadahPetunjuk);

		_panelPetunjuk = BuatKartu(out StyleBoxFlat gayaPetunjuk);
		gayaPetunjuk.BorderColor = new Color(_warnaEmas.R, _warnaEmas.G, _warnaEmas.B, 0.65f);
		gayaPetunjuk.SetCornerRadiusAll(16);
		gayaPetunjuk.ContentMarginLeft = 16;
		gayaPetunjuk.ContentMarginRight = 16;
		gayaPetunjuk.ContentMarginTop = 7;
		gayaPetunjuk.ContentMarginBottom = 7;
		_panelPetunjuk.Visible = false;
		wadahPetunjuk.AddChild(_panelPetunjuk);

		_labelPetunjuk = BuatLabel("", 15, _warnaEmas);
		_panelPetunjuk.AddChild(_labelPetunjuk);
	}

	// Atas tengah layar: Banner notifikasi pesan
	private void BangunBannerNotifikasi(Control wadahUtama)
	{
		CenterContainer wadahNotif = new CenterContainer();
		wadahNotif.AnchorLeft = 0f;
		wadahNotif.AnchorRight = 1f;
		wadahNotif.AnchorTop = 0f;
		wadahNotif.AnchorBottom = 0f;
		wadahNotif.OffsetTop = 24f;
		wadahNotif.OffsetBottom = 86f;
		wadahNotif.MouseFilter = Control.MouseFilterEnum.Ignore;
		wadahUtama.AddChild(wadahNotif);

		_panelNotif = BuatKartu(out _gayaPanelNotif);
		_gayaPanelNotif.BorderColor = new Color(_warnaKuning.R, _warnaKuning.G, _warnaKuning.B, 0.70f);
		_gayaPanelNotif.ContentMarginLeft = 18;
		_gayaPanelNotif.ContentMarginRight = 18;
		_panelNotif.Visible = false;
		wadahNotif.AddChild(_panelNotif);

		_labelNotif = BuatLabel("", 15, _warnaTeksUtama);
		_labelNotif.HorizontalAlignment = HorizontalAlignment.Center;
		_panelNotif.AddChild(_labelNotif);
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

	private void BangunOverlayPause(Control wadahUtama)
	{
		_overlayPause = new Control();
		_overlayPause.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_overlayPause.MouseFilter = Control.MouseFilterEnum.Stop;
		_overlayPause.Visible = false;
		wadahUtama.AddChild(_overlayPause);

		ColorRect redup = new ColorRect();
		redup.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		redup.Color = new Color(0.03f, 0.03f, 0.05f, 0.65f);
		_overlayPause.AddChild(redup);

		CenterContainer tengah = new CenterContainer();
		tengah.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_overlayPause.AddChild(tengah);

		PanelContainer kartu = BuatKartu(out StyleBoxFlat gaya);
		gaya.ContentMarginLeft = 28;
		gaya.ContentMarginRight = 28;
		gaya.ContentMarginTop = 22;
		gaya.ContentMarginBottom = 22;
		kartu.MouseFilter = Control.MouseFilterEnum.Stop;
		tengah.AddChild(kartu);

		VBoxContainer isi = new VBoxContainer();
		isi.AddThemeConstantOverride("separation", 12);
		kartu.AddChild(isi);

		Label judul = BuatLabel("PERMAINAN DIJEDA", 22, _warnaTeksUtama);
		judul.HorizontalAlignment = HorizontalAlignment.Center;
		isi.AddChild(judul);

		Button btnLanjut = new Button();
		btnLanjut.Text = "Lanjutkan (Esc)";
		btnLanjut.CustomMinimumSize = new Vector2(210f, 38f);
		btnLanjut.Pressed += () => GameManager.Instance?.SetPause(false);
		isi.AddChild(btnLanjut);

		Button btnUlang = new Button();
		btnUlang.Text = "Main Lagi";
		btnUlang.CustomMinimumSize = new Vector2(210f, 38f);
		btnUlang.Pressed += SaatKlikMainLagi;
		isi.AddChild(btnUlang);
	}

	private void BangunOverlayAkhir(Control wadahUtama)
	{
		_overlayAkhir = new Control();
		_overlayAkhir.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_overlayAkhir.MouseFilter = Control.MouseFilterEnum.Stop;
		_overlayAkhir.Visible = false;
		wadahUtama.AddChild(_overlayAkhir);

		ColorRect latar = new ColorRect();
		latar.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		latar.Color = new Color(0.03f, 0.03f, 0.05f, 1f);
		_overlayAkhir.AddChild(latar);

		_videoAkhir = new VideoStreamPlayer();
		_videoAkhir.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_videoAkhir.Expand = true;
		_videoAkhir.Finished += TampilkanPanelAkhir;
		_overlayAkhir.AddChild(_videoAkhir);

		_bgmAkhir = new AudioStreamPlayer();
		_bgmAkhir.VolumeDb = -8.0f;
		_overlayAkhir.AddChild(_bgmAkhir);

		_labelSkipAkhir = BuatLabel("Tekan [Spasi] untuk melewati", 16, new Color(0.95f, 0.95f, 0.96f, 0.80f));
		_labelSkipAkhir.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
		_labelSkipAkhir.GrowHorizontal = Control.GrowDirection.Begin;
		_labelSkipAkhir.GrowVertical = Control.GrowDirection.Begin;
		_labelSkipAkhir.OffsetRight = -24f;
		_labelSkipAkhir.OffsetBottom = -18f;
		_overlayAkhir.AddChild(_labelSkipAkhir);

		CenterContainer wadahTombol = new CenterContainer();
		wadahTombol.AnchorLeft = 0f;
		wadahTombol.AnchorRight = 1f;
		wadahTombol.AnchorTop = 1f;
		wadahTombol.AnchorBottom = 1f;
		wadahTombol.OffsetTop = -175f;
		wadahTombol.OffsetBottom = -28f;
		_overlayAkhir.AddChild(wadahTombol);

		_panelAkhir = BuatKartu(out StyleBoxFlat gayaAkhir);
		gayaAkhir.ContentMarginLeft = 26;
		gayaAkhir.ContentMarginRight = 26;
		gayaAkhir.ContentMarginTop = 16;
		gayaAkhir.ContentMarginBottom = 16;
		_panelAkhir.MouseFilter = Control.MouseFilterEnum.Stop;
		_panelAkhir.Visible = false;
		wadahTombol.AddChild(_panelAkhir);

		VBoxContainer isiAkhir = new VBoxContainer();
		isiAkhir.AddThemeConstantOverride("separation", 10);
		_panelAkhir.AddChild(isiAkhir);

		_labelJudulAkhir = BuatLabel("", 22, _warnaTeksUtama);
		_labelJudulAkhir.HorizontalAlignment = HorizontalAlignment.Center;
		isiAkhir.AddChild(_labelJudulAkhir);

		_labelSubAkhir = BuatLabel("", 14, _warnaTeksRedup);
		_labelSubAkhir.HorizontalAlignment = HorizontalAlignment.Center;
		isiAkhir.AddChild(_labelSubAkhir);

		HBoxContainer barisTombol = new HBoxContainer();
		barisTombol.AddThemeConstantOverride("separation", 14);
		barisTombol.Alignment = BoxContainer.AlignmentMode.Center;
		isiAkhir.AddChild(barisTombol);

		Button btnMainLagi = new Button();
		btnMainLagi.Text = "Main Lagi";
		btnMainLagi.CustomMinimumSize = new Vector2(140f, 38f);
		btnMainLagi.Pressed += SaatKlikMainLagi;
		barisTombol.AddChild(btnMainLagi);

		Button btnKeluar = new Button();
		btnKeluar.Text = "Keluar";
		btnKeluar.CustomMinimumSize = new Vector2(120f, 38f);
		btnKeluar.Pressed += () => GetTree().Quit();
		barisTombol.AddChild(btnKeluar);
	}

	private void HubungkanSinyal()
	{
		if (GameManager.Instance != null)
		{
			GameManager.Instance.BateraiBerubah += SaatBateraiBerubah;
			GameManager.Instance.ProgresBerubah += SaatProgresBerubah;
			GameManager.Instance.PintuPerpustakaanTerbuka += SaatPintuPerpusTerbuka;
			GameManager.Instance.PesanMuncul += SaatPesanMuncul;
			GameManager.Instance.StatusPauseBerubah += SaatStatusPauseBerubah;
			GameManager.Instance.PermainanMenang += SaatPermainanMenang;
			GameManager.Instance.PermainanKalah += SaatPermainanKalah;
		}

		// Cari RayInteraksi milik Player secara otomatis untuk membaca teks petunjuk [E]
		_interaksiPlayer = GetTree().CurrentScene?.FindChild("RayInteraksi", true, false) as InteraksiPlayer;
		if (_interaksiPlayer != null)
			_interaksiPlayer.PetunjukBerubah += SaatPetunjukBerubah;
	}

	private void SinkronkanDataAwal()
	{
		if (GameManager.Instance != null)
		{
			_barBaterai.MaxValue = GameManager.Instance.BateraiAwal;
			SaatBateraiBerubah(GameManager.Instance.BateraiSekarang, GameManager.Instance.ApakahBateraiKritis);
			SaatProgresBerubah(GameManager.Instance.JumlahStopkontakDiperiksa, GameManager.Instance.TargetStopkontak);

			if (GameManager.Instance.ApakahPintuPerpusTerbuka)
				SaatPintuPerpusTerbuka();
		}

		if (_interaksiPlayer != null)
			SaatPetunjukBerubah(_interaksiPlayer.TeksPetunjukSekarang);
	}

	private void SaatBateraiBerubah(float bateraiSekarang, bool isKritis)
	{
		string teksBaru = $"{bateraiSekarang:0.0}%";
		if (teksBaru != _teksBateraiTerakhir)
		{
			_teksBateraiTerakhir = teksBaru;
			_labelBaterai.Text = teksBaru;
		}
		_barBaterai.Value = bateraiSekarang;

		if (GameManager.Instance != null)
		{
			int totalDetik = Mathf.CeilToInt(GameManager.Instance.HitungSisaWaktuDetik());
			if (totalDetik != _detikWaktuTerakhir)
			{
				_detikWaktuTerakhir = totalDetik;
				int menit = totalDetik / 60;
				int detik = totalDetik % 60;
				_labelWaktu.Text = $"Sisa waktu ~ {menit:00}:{detik:00}";
			}
		}

		// Ganti warna bar hanya saat tingkat warna baterai berpindah
		int tingkatWarna = bateraiSekarang < 1.0f ? 2 : (bateraiSekarang < 1.8f ? 1 : 0);
		if (tingkatWarna != _tingkatWarnaTerakhir)
		{
			_tingkatWarnaTerakhir = tingkatWarna;
			if (tingkatWarna == 2)
			{
				_gayaIsiBar.BgColor = _warnaMerah;
				_labelBaterai.AddThemeColorOverride("font_color", _warnaMerah);
				_labelWaktu.AddThemeColorOverride("font_color", _warnaMerah);
			}
			else if (tingkatWarna == 1)
			{
				_gayaIsiBar.BgColor = _warnaKuning;
				_labelBaterai.AddThemeColorOverride("font_color", _warnaKuning);
				_labelWaktu.AddThemeColorOverride("font_color", _warnaKuning);
			}
			else
			{
				_gayaIsiBar.BgColor = _warnaHijau;
				_labelBaterai.AddThemeColorOverride("font_color", _warnaTeksUtama);
				_labelWaktu.AddThemeColorOverride("font_color", _warnaTeksRedup);
			}
		}

		bool tampilKritis = isKritis || bateraiSekarang <= 0f;
		_sedangKritis = isKritis;
		_labelKritis.Visible = tampilKritis;

		if (!isKritis && bateraiSekarang > 0f)
		{
			_waktuKedip = 0f;
			if (_kritisTerakhir)
				_gayaPanelBaterai.BorderColor = _warnaGarisNormal;
		}
		_kritisTerakhir = isKritis;
	}

	private void SaatProgresBerubah(int jumlahSekarang, int target)
	{
		_labelProgres.Text = $"Stopkontak: {jumlahSekarang}/{target}";
		PerbaruiChecklistArea();

		if (jumlahSekarang < target)
		{
			_wadahChecklist.Visible = true;
			_labelTujuan.Text = "Tujuan: Periksa ruangan yang belum selesai";
			_labelTujuan.AddThemeColorOverride("font_color", _warnaTeksRedup);
		}
	}

	private void PerbaruiChecklistArea()
	{
		if (GameManager.Instance == null)
			return;

		foreach (var kv in _checklistArea)
		{
			int sekarang = GameManager.Instance.AmbilProgresArea(kv.Key);
			int targetArea = GameManager.Instance.AmbilTargetArea(kv.Key);
			bool selesai = targetArea > 0 && sekarang >= targetArea;

			Label node = kv.Value.Node;
			string tanda = selesai ? "[✓]" : "[ ]";
			node.Text = $"{tanda} {kv.Value.LabelTampil} ({sekarang}/{targetArea})";
			node.AddThemeColorOverride(
				"font_color",
				selesai ? new Color(_warnaHijau.R, _warnaHijau.G, _warnaHijau.B, 0.90f) : _warnaTeksUtama
			);
		}
	}

	private void SaatPintuPerpusTerbuka()
	{
		_wadahChecklist.Visible = false;
		_labelTujuan.Text = "Tujuan: Pintu Perpustakaan terbuka (dekat Kelas 5)!";
		_labelTujuan.AddThemeColorOverride("font_color", _warnaHijau);
		TampilkanNotifikasi("Pintu Perpustakaan sudah terbuka! Masuk & cari stopkontak aktif!", _warnaHijau, 5.0f);
	}

	private void SaatPetunjukBerubah(string teksBaru)
	{
		bool adaObjek = !string.IsNullOrEmpty(teksBaru);
		_panelPetunjuk.Visible = adaObjek;
		_labelPetunjuk.Text = teksBaru;

		// Sorot titik bidik saat sedang mengarah ke stopkontak atau pintu
		if (adaObjek)
		{
			_titikBidik.CustomMinimumSize = new Vector2(11f, 11f);
			_gayaTitikBidik.BgColor = _warnaEmas;
		}
		else
		{
			_titikBidik.CustomMinimumSize = new Vector2(8f, 8f);
			_gayaTitikBidik.BgColor = new Color(1f, 1f, 1f, 0.90f);
		}
	}

	private void SaatPesanMuncul(string teksPesan)
	{
		Color warnaGaris = _warnaKuning;
		float durasi = 3.2f;

		if (teksPesan.Contains("PERINGATAN") || teksPesan.Contains("habis"))
		{
			warnaGaris = _warnaMerah;
			durasi = 4.2f;
		}
		else if (teksPesan.Contains("terbuka") || teksPesan.Contains("MENANG"))
		{
			warnaGaris = _warnaHijau;
			durasi = 5.0f;
		}

		TampilkanNotifikasi(teksPesan, warnaGaris, durasi);
	}

	private void TampilkanNotifikasi(string teks, Color warnaGaris, float durasi)
	{
		_labelNotif.Text = teks;
		_gayaPanelNotif.BorderColor = new Color(warnaGaris.R, warnaGaris.G, warnaGaris.B, 0.85f);
		_panelNotif.Modulate = Colors.White;
		_panelNotif.Visible = true;
		_sisaWaktuNotif = durasi;
	}

	private void SaatStatusPauseBerubah(bool sedangPause)
	{
		if (_overlayPause == null)
			return;

		if (GameManager.Instance != null && GameManager.Instance.PermainanSelesai)
		{
			_overlayPause.Visible = false;
			return;
		}

		_overlayPause.Visible = sedangPause;
	}

	private void SaatPermainanMenang() => MulaiLayarAkhir(menang: true);

	private void SaatPermainanKalah() => MulaiLayarAkhir(menang: false);

	private void MulaiLayarAkhir(bool menang)
	{
		if (_overlayPause != null)
			_overlayPause.Visible = false;

		if (_wadahHudBermain != null)
			_wadahHudBermain.Visible = false;

		GetTree().CurrentScene?.GetNodeOrNull<AudioStreamPlayer>("BgmGame")?.Stop();

		_overlayAkhir.Visible = true;
		_panelAkhir.Visible = false;
		_labelSkipAkhir.Visible = true;

		if (menang)
		{
			_labelJudulAkhir.Text = "MISI SELESAI — LAPTOP TERISI DAYA!";
			_labelJudulAkhir.AddThemeColorOverride("font_color", _warnaHijau);
			_labelSubAkhir.Text = "Kamu berhasil menemukan stopkontak aktif tepat waktu.";
		}
		else
		{
			_labelJudulAkhir.Text = "GAME OVER — BATERAI LAPTOP HABIS (0%)";
			_labelJudulAkhir.AddThemeColorOverride("font_color", _warnaMerah);
			_labelSubAkhir.Text = "Baterai keburu habis sebelum tugas sempat dikumpulkan.";
		}

		string jalurBgm = menang
			? "res://assets/audio/bgm_menang_riang.mp3"
			: "res://assets/audio/bgm_kalah_sedih.mp3";
		AudioStream laguAkhir = ResourceLoader.Load<AudioStream>(jalurBgm);
		if (_bgmAkhir != null && laguAkhir != null)
		{
			_bgmAkhir.Stop();
			_bgmAkhir.Stream = laguAkhir;
			_bgmAkhir.Play();
		}

		string jalurVideo = menang
			? "res://assets/video/mission_complete.ogv"
			: "res://assets/video/game_over.ogv";
		VideoStream video = ResourceLoader.Load<VideoStream>(jalurVideo);
		if (video != null)
		{
			_videoAkhir.Stream = video;
			_videoAkhir.Visible = true;
			_videoAkhir.Play();
		}
		else
		{
			TampilkanPanelAkhir();
		}
	}

	private void TampilkanPanelAkhir()
	{
		if (_labelSkipAkhir != null)
			_labelSkipAkhir.Visible = false;

		if (_panelAkhir != null)
			_panelAkhir.Visible = true;
	}

	private void SaatKlikMainLagi()
	{
		_bgmAkhir?.Stop();
		GetTree().Paused = false;
		GameManager.Instance?.ResetPermainan();
		GetTree().ReloadCurrentScene();
	}
}
