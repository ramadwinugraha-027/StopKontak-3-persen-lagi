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

	private static readonly (string Kunci, string NodeNama, string Nama)[] _urutanTampilArea =
	{
		("Kelas1", "ItemKelas1", "Kelas 1"),
		("Kelas4", "ItemKelas4", "Kelas 4"),
		("Kelas2", "ItemKelas2", "Kelas 2"),
		("Kelas5", "ItemKelas5", "Kelas 5"),
		("Kelas3", "ItemKelas3", "Aula"),
		("Lorong", "ItemLorong", "Lorong"),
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
	private ColorRect _latarAkhir;
	private VideoStreamPlayer _videoAkhir;
	private AudioStreamPlayer _bgmAkhir;
	private Label _labelSkipAkhir;
	private PanelContainer _panelAkhir;
	private Label _labelStatusAkhir;
	private Label _labelJudulAkhir;
	private Label _labelSubAkhir;
	private Label _nilaiStatBaterai;
	private Label _nilaiStatWaktu;
	private Label _nilaiStatStopkontak;
	private Label _labelRekorAkhir;

	private Button _btnLanjut;
	private Button _btnUlang;
	private Button _btnMenuPause;
	private Button _btnMainLagi;
	private Button _btnMenuUtama;
	private bool _hasilAkhirMenang = false;

	private InteraksiPlayer _interaksiPlayer;

	private bool _sedangKritis = false;
	private float _waktuKedip = 0f;
	private float _sisaWaktuNotif = 0f;
	private string _teksBateraiTerakhir = "";
	private int _detikWaktuTerakhir = -1;
	private int _tingkatWarnaTerakhir = -1;
	private bool _kritisTerakhir = false;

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
		AmbilReferensiNode();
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

		if (_btnLanjut != null && IsInstanceValid(_btnLanjut))
			_btnLanjut.Pressed -= SaatKlikLanjut;
		if (_btnUlang != null && IsInstanceValid(_btnUlang))
			_btnUlang.Pressed -= SaatKlikMainLagi;
		if (_btnMenuPause != null && IsInstanceValid(_btnMenuPause))
			_btnMenuPause.Pressed -= SaatKlikMenuUtama;
		if (_btnMainLagi != null && IsInstanceValid(_btnMainLagi))
			_btnMainLagi.Pressed -= SaatKlikMainLagi;
		if (_btnMenuUtama != null && IsInstanceValid(_btnMenuUtama))
			_btnMenuUtama.Pressed -= SaatKlikMenuUtama;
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

		if (_sedangKritis && _labelKritis != null)
		{
			_waktuKedip += dt;
			float alfa = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(_waktuKedip * 5.0f));
			_labelKritis.Modulate = new Color(1f, 1f, 1f, alfa);
			if (_gayaPanelBaterai != null)
				_gayaPanelBaterai.BorderColor = new Color(_warnaMerah.R, _warnaMerah.G, _warnaMerah.B, 0.35f + 0.65f * alfa);
		}

		if (_sisaWaktuNotif > 0f && _panelNotif != null)
		{
			_sisaWaktuNotif -= dt;
			if (_sisaWaktuNotif <= 0f)
				_panelNotif.Visible = false;
			else if (_sisaWaktuNotif < 0.6f)
				_panelNotif.Modulate = new Color(1f, 1f, 1f, _sisaWaktuNotif / 0.6f);
			else
				_panelNotif.Modulate = Colors.White;
		}
	}

	// Mengambil node UI yang sudah disusun di HUD.tscn
	private void AmbilReferensiNode()
	{
		_wadahHudBermain = GetNode<Control>("WadahUtama/WadahHudBermain");

		PanelContainer panelBaterai = GetNode<PanelContainer>("WadahUtama/WadahHudBermain/PanelBaterai");
		_gayaPanelBaterai = panelBaterai.GetThemeStylebox("panel") as StyleBoxFlat;
		_labelBaterai = panelBaterai.GetNode<Label>("IsiBaterai/BarisJudulBaterai/LabelBaterai");
		_barBaterai = panelBaterai.GetNode<ProgressBar>("IsiBaterai/BarBaterai");
		_gayaIsiBar = _barBaterai.GetThemeStylebox("fill") as StyleBoxFlat;
		_labelWaktu = panelBaterai.GetNode<Label>("IsiBaterai/LabelWaktu");
		_labelKritis = panelBaterai.GetNode<Label>("IsiBaterai/LabelKritis");

		Control isiProgres = GetNode<Control>("WadahUtama/WadahHudBermain/PanelProgres/IsiProgres");
		_labelProgres = isiProgres.GetNode<Label>("LabelProgres");
		_wadahChecklist = isiProgres.GetNode<GridContainer>("WadahChecklist");
		_labelTujuan = isiProgres.GetNode<Label>("LabelTujuan");

		foreach (var (kunci, nodeNama, nama) in _urutanTampilArea)
		{
			Label item = _wadahChecklist.GetNode<Label>(nodeNama);
			_checklistArea[kunci] = (nama, item);
		}

		_titikBidik = GetNode<Panel>("WadahUtama/WadahHudBermain/WadahCrosshair/TitikBidik");
		_gayaTitikBidik = _titikBidik.GetThemeStylebox("panel") as StyleBoxFlat;

		_panelPetunjuk = GetNode<PanelContainer>("WadahUtama/WadahHudBermain/WadahPetunjuk/PanelPetunjuk");
		_labelPetunjuk = _panelPetunjuk.GetNode<Label>("LabelPetunjuk");

		_panelNotif = GetNode<PanelContainer>("WadahUtama/WadahHudBermain/WadahNotif/PanelNotif");
		_gayaPanelNotif = _panelNotif.GetThemeStylebox("panel") as StyleBoxFlat;
		_labelNotif = _panelNotif.GetNode<Label>("LabelNotif");

		_overlayPause = GetNode<Control>("WadahUtama/OverlayPause");
		_btnLanjut = _overlayPause.GetNode<Button>("Tengah/KartuPause/IsiPause/BtnLanjut");
		_btnUlang = _overlayPause.GetNode<Button>("Tengah/KartuPause/IsiPause/BtnUlang");
		_btnMenuPause = _overlayPause.GetNodeOrNull<Button>("Tengah/KartuPause/IsiPause/BtnMenuPause");

		_overlayAkhir = GetNode<Control>("WadahUtama/OverlayAkhir");
		_latarAkhir = _overlayAkhir.GetNode<ColorRect>("LatarAkhir");
		_videoAkhir = _overlayAkhir.GetNode<VideoStreamPlayer>("VideoAkhir");
		_bgmAkhir = _overlayAkhir.GetNode<AudioStreamPlayer>("BgmAkhir");
		_labelSkipAkhir = _overlayAkhir.GetNode<Label>("LabelSkipAkhir");
		_panelAkhir = _overlayAkhir.GetNode<PanelContainer>("WadahTombolAkhir/PanelAkhir");
		_labelStatusAkhir = _panelAkhir.GetNode<Label>("IsiAkhir/BarisKicker/LabelStatusAkhir");
		_labelJudulAkhir = _panelAkhir.GetNode<Label>("IsiAkhir/LabelJudulAkhir");
		_labelSubAkhir = _panelAkhir.GetNode<Label>("IsiAkhir/LabelSubAkhir");
		_nilaiStatBaterai = _panelAkhir.GetNode<Label>("IsiAkhir/BarisStatAkhir/KolomBaterai/NilaiStatBaterai");
		_nilaiStatWaktu = _panelAkhir.GetNode<Label>("IsiAkhir/BarisStatAkhir/KolomWaktu/NilaiStatWaktu");
		_nilaiStatStopkontak = _panelAkhir.GetNode<Label>("IsiAkhir/BarisStatAkhir/KolomStopkontak/NilaiStatStopkontak");
		_labelRekorAkhir = _panelAkhir.GetNode<Label>("IsiAkhir/LabelRekorAkhir");
		_btnMainLagi = _panelAkhir.GetNode<Button>("IsiAkhir/BarisTombolAkhir/BtnMainLagi");
		_btnMenuUtama = _panelAkhir.GetNode<Button>("IsiAkhir/BarisTombolAkhir/BtnMenuUtama");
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

		_interaksiPlayer = GetTree().CurrentScene?.FindChild("RayInteraksi", true, false) as InteraksiPlayer;
		if (_interaksiPlayer != null)
			_interaksiPlayer.PetunjukBerubah += SaatPetunjukBerubah;

		_videoAkhir.Finished += TampilkanPanelAkhir;
		_btnLanjut.Pressed += SaatKlikLanjut;
		_btnUlang.Pressed += SaatKlikMainLagi;
		if (_btnMenuPause != null)
			_btnMenuPause.Pressed += SaatKlikMenuUtama;
		_btnMainLagi.Pressed += SaatKlikMainLagi;
		_btnMenuUtama.Pressed += SaatKlikMenuUtama;
	}

	private void SinkronkanDataAwal()
	{
		_panelPetunjuk.Visible = false;
		_panelNotif.Visible = false;
		_overlayPause.Visible = false;
		_overlayAkhir.Visible = false;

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

		int tingkatWarna = bateraiSekarang < 1.0f ? 2 : (bateraiSekarang < 1.8f ? 1 : 0);
		if (tingkatWarna != _tingkatWarnaTerakhir)
		{
			_tingkatWarnaTerakhir = tingkatWarna;
			Color warna = tingkatWarna == 2 ? _warnaMerah : (tingkatWarna == 1 ? _warnaKuning : _warnaHijau);
			if (_gayaIsiBar != null)
				_gayaIsiBar.BgColor = warna;

			_labelBaterai.AddThemeColorOverride("font_color", tingkatWarna == 0 ? _warnaTeksUtama : warna);
			_labelWaktu.AddThemeColorOverride("font_color", tingkatWarna == 0 ? _warnaTeksRedup : warna);
		}

		_sedangKritis = isKritis;
		_labelKritis.Visible = isKritis || bateraiSekarang <= 0f;

		if (!isKritis && bateraiSekarang > 0f)
		{
			_waktuKedip = 0f;
			if (_kritisTerakhir && _gayaPanelBaterai != null)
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

		_titikBidik.CustomMinimumSize = adaObjek ? new Vector2(11f, 11f) : new Vector2(8f, 8f);
		if (_gayaTitikBidik != null)
			_gayaTitikBidik.BgColor = adaObjek ? _warnaEmas : new Color(1f, 1f, 1f, 0.90f);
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
		if (_gayaPanelNotif != null)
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
		_hasilAkhirMenang = menang;
		_overlayPause.Visible = false;
		_wadahHudBermain.Visible = false;

		GetTree().CurrentScene?.GetNodeOrNull<AudioStreamPlayer>("BgmGame")?.Stop();

		// Latar gelap penuh selama video cutscene diputar
		_latarAkhir.Color = new Color(0.03f, 0.03f, 0.05f, 1f);
		_overlayAkhir.Visible = true;
		_panelAkhir.Visible = false;
		_labelSkipAkhir.Visible = true;

		if (menang)
		{
			_labelStatusAkhir.Text = "MISI SELESAI";
			_labelStatusAkhir.AddThemeColorOverride("font_color", new Color(0.65f, 0.85f, 0.70f, 1f));
			_labelJudulAkhir.Text = "LAPTOP TERISI DAYA";
			_labelSubAkhir.Text = "Kamu berhasil menemukan stopkontak aktif tepat waktu.";
			_btnMainLagi.Text = "MAIN LAGI";
		}
		else
		{
			_labelStatusAkhir.Text = "GAME OVER";
			_labelStatusAkhir.AddThemeColorOverride("font_color", new Color(0.90f, 0.55f, 0.53f, 1f));
			_labelJudulAkhir.Text = "BATERAI LAPTOP HABIS";
			_labelSubAkhir.Text = "Baterai mencapai 0% sebelum tugas sempat dikumpulkan.";
			_btnMainLagi.Text = "COBA LAGI";
		}

		PerbaruiStatistikLayarAkhir(menang);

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

	private void PerbaruiStatistikLayarAkhir(bool menang)
	{
		if (GameManager.Instance == null)
			return;

		GameManager gm = GameManager.Instance;
		_nilaiStatBaterai.Text = $"{gm.BateraiSekarang:0.0}%";
		_nilaiStatBaterai.AddThemeColorOverride(
			"font_color",
			menang ? new Color(0.51f, 0.83f, 0.59f, 1f) : _warnaMerah
		);
		_nilaiStatWaktu.Text = GameManager.FormatWaktu(gm.WaktuBermainDetik);
		_nilaiStatStopkontak.Text = $"{gm.JumlahStopkontakDiperiksa} / {gm.TargetStopkontak}";

		if (gm.SudahPunyaRekor)
		{
			string waktuRekor = GameManager.FormatWaktu(gm.RekorWaktuTercepat);
			string teksRekor = $"Rekor Terbaik: {gm.RekorBateraiTerbaik:0.0}% ({waktuRekor})";
			if (menang && gm.ApakahRekorBaru)
			{
				_labelRekorAkhir.Text = $"{teksRekor}  —  Rekor Baru";
				_labelRekorAkhir.AddThemeColorOverride("font_color", _warnaEmas);
			}
			else
			{
				_labelRekorAkhir.Text = teksRekor;
				_labelRekorAkhir.AddThemeColorOverride("font_color", _warnaTeksRedup);
			}
			_labelRekorAkhir.Visible = true;
		}
		else
		{
			_labelRekorAkhir.Visible = false;
		}
	}

	private void TampilkanPanelAkhir()
	{
		_labelSkipAkhir.Visible = false;

		// Sembunyikan video dan buat latar menjadi semi-transparan agar ruangan 3D terlihat samar di belakang
		if (_videoAkhir != null)
			_videoAkhir.Visible = false;

		if (_latarAkhir != null)
		{
			_latarAkhir.Color = _hasilAkhirMenang
				? new Color(0.04f, 0.04f, 0.05f, 0.82f)
				: new Color(0.08f, 0.03f, 0.04f, 0.85f);
		}

		_panelAkhir.Modulate = new Color(1f, 1f, 1f, 0f);
		_panelAkhir.Visible = true;
		Tween animasi = CreateTween();
		animasi.TweenProperty(_panelAkhir, "modulate:a", 1f, 0.35f);
	}

	private void SaatKlikLanjut() => GameManager.Instance?.SetPause(false);

	private void SaatKlikMenuUtama()
	{
		_bgmAkhir?.Stop();
		GameManager.Instance?.HentikanPermainan();

		// Otomatis ke MainMenu.tscn jika sudah dibuat, atau kembali ke main_scene project (Opening.tscn)
		string jalurMenu = ResourceLoader.Exists("res://scenes/MainMenu.tscn")
			? "res://scenes/MainMenu.tscn"
			: ProjectSettings.GetSetting("application/run/main_scene", "res://scenes/Opening.tscn").AsString();

		GetTree().ChangeSceneToFile(jalurMenu);
	}

	private void SaatKlikMainLagi()
	{
		_bgmAkhir?.Stop();
		GetTree().Paused = false;
		GameManager.Instance?.ResetPermainan();
		GetTree().ReloadCurrentScene();
	}
}
