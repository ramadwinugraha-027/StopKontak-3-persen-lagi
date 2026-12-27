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
		}

		if (_interaksiPlayer != null && IsInstanceValid(_interaksiPlayer))
			_interaksiPlayer.PetunjukBerubah -= SaatPetunjukBerubah;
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

		BangunPanelBaterai(wadahUtama);
		BangunPanelProgres(wadahUtama);
		BangunCrosshairDanPetunjuk(wadahUtama);
		BangunBannerNotifikasi(wadahUtama);
	}

	// Panel kiri atas: Baterai HP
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

	private void HubungkanSinyal()
	{
		if (GameManager.Instance != null)
		{
			GameManager.Instance.BateraiBerubah += SaatBateraiBerubah;
			GameManager.Instance.ProgresBerubah += SaatProgresBerubah;
			GameManager.Instance.PintuPerpustakaanTerbuka += SaatPintuPerpusTerbuka;
			GameManager.Instance.PesanMuncul += SaatPesanMuncul;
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
}
