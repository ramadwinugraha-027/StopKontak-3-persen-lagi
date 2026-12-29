using Godot;
using System.Collections.Generic;

public partial class GameManager : Node
{
	// Menyimpan referensi tunggal GameManager agar mudah dipanggil dari script lain
	public static GameManager Instance { get; private set; }

	// Pengaturan baterai (bisa disesuaikan kapan saja sesuai hasil pengujian)
	public float BateraiAwal { get; set; } = 3.0f;
	public float DurasiBateraiDetik { get; set; } = 240.0f;
	public float BatasBateraiKritis { get; set; } = 1.0f;
	public float PengaliLari { get; set; } = 1.25f;

	// Pengaturan efek suara peringatan baterai kritis (< 1%)
	public float VolumeKritisDb { get; set; } = -6.0f;
	public float KritisMulaiDetik { get; set; } = 0.0f;
	public float KritisSelesaiDetik { get; set; } = 0.0f;
	// Jeda pengulangan bunyi baterai kritis (isi 0f jika hanya ingin bunyi 1 kali)
	public float JedaPeringatanKritisDetik { get; set; } = 6.0f;

	// Status baterai saat ini
	public float BateraiSekarang { get; private set; } = 3.0f;
	public bool ApakahBateraiKritis => BateraiSekarang > 0f && BateraiSekarang < BatasBateraiKritis;

	// Jumlah stopkontak mati di kelas dan lorong yang harus diperiksa
	public int TargetStopkontak { get; private set; } = 13;
	public int JumlahStopkontakDiperiksa { get; private set; } = 0;

	public static readonly string[] UrutanArea = { "Kelas1", "Kelas2", "Kelas3", "Kelas4", "Kelas5", "Lorong" };

	private readonly Dictionary<string, int> _targetPerArea = new()
	{
		{ "Kelas1", 2 },
		{ "Kelas2", 2 },
		{ "Kelas3", 2 },
		{ "Kelas4", 2 },
		{ "Kelas5", 2 },
		{ "Lorong", 3 },
	};

	private readonly Dictionary<string, int> _progresPerArea = new();

	// Status permainan
	public bool ApakahPintuPerpusTerbuka { get; private set; } = false;
	public bool PermainanAktif { get; private set; } = false;
	public bool SedangPause { get; private set; } = false;
	public bool PermainanSelesai { get; private set; } = false;
	public bool SedangBerlari { get; set; } = false;

	// Waktu tempuh permainan dan rekor terbaik (disimpan lokal di user://highscore.cfg)
	private const string JalurFileRekor = "user://highscore.cfg";
	public float WaktuBermainDetik { get; private set; } = 0f;
	public bool SudahPunyaRekor { get; private set; } = false;
	public float RekorBateraiTerbaik { get; private set; } = 0f;
	public float RekorWaktuTercepat { get; private set; } = 0f;
	public bool ApakahRekorBaru { get; private set; } = false;

	private bool _sudahPeringatanKritis = false;
	private float _bateraiTerakhirDicetak = 3.0f;
	private float _waktuUpdateHudBaterai = 0f;
	private float _waktuJedaKritis = 0f;

	private AudioStreamPlayer _audioKritis;

	// Sinyal untuk memberi kabar ke Pintu, HUD, dan Audio setiap ada perubahan
	[Signal]
	public delegate void ProgresBerubahEventHandler(int jumlahSekarang, int target);

	[Signal]
	public delegate void PintuPerpustakaanTerbukaEventHandler();

	[Signal]
	public delegate void PesanMunculEventHandler(string teksPesan);

	[Signal]
	public delegate void BateraiBerubahEventHandler(float bateraiSekarang, bool isKritis);

	[Signal]
	public delegate void StatusPauseBerubahEventHandler(bool sedangPause);

	[Signal]
	public delegate void PermainanMenangEventHandler();

	[Signal]
	public delegate void PermainanKalahEventHandler();

	public override void _Ready()
	{
		Instance = this;
		// Tetap aktif saat game di-pause agar tombol Esc bisa dipakai untuk melanjutkan
		ProcessMode = ProcessModeEnum.Always;
		SiapkanAudioSistem();
		MuatRekorTerbaik();
	}

	private void SiapkanAudioSistem()
	{
		_audioKritis = BuatPemutarAudio("AudioBateraiKritis", "res://assets/audio/lowBattery.mp3", VolumeKritisDb);
	}

	private AudioStreamPlayer BuatPemutarAudio(string nama, string jalurAudio, float volumeDb)
	{
		AudioStreamPlayer pemutar = new AudioStreamPlayer();
		pemutar.Name = nama;
		pemutar.Stream = ResourceLoader.Load<AudioStream>(jalurAudio);
		pemutar.VolumeDb = volumeDb;
		AddChild(pemutar);
		return pemutar;
	}

	private void PutarSuaraKritis()
	{
		if (_audioKritis == null || _audioKritis.Stream == null)
			return;

		_audioKritis.VolumeDb = VolumeKritisDb;
		_audioKritis.Play(KritisMulaiDetik);
	}

	private void HentikanSuaraKritis()
	{
		if (_audioKritis != null && _audioKritis.Playing)
			_audioKritis.Stop();
	}

	private void PantauBatasSuara()
	{
		if (_audioKritis != null && _audioKritis.Playing && KritisSelesaiDetik > KritisMulaiDetik)
		{
			if (_audioKritis.GetPlaybackPosition() >= KritisSelesaiDetik)
				_audioKritis.Stop();
		}
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		// Tekan Esc saat bermain untuk membuka atau menutup Pause
		if (PermainanAktif && !PermainanSelesai && @event.IsActionPressed("pause"))
		{
			TogglePause();
		}
	}

	public override void _Process(double delta)
	{
		// Tetap pantau batas detik akhir audio meskipun permainan baru selesai/menang
		PantauBatasSuara();

		if (!PermainanAktif || SedangPause || PermainanSelesai)
			return;

		// Hitung durasi waktu bermain aktif
		WaktuBermainDetik += (float)delta;

		// Hitung pengurangan baterai per detik (lebih cepat sedikit saat berlari)
		float lajuDasar = BateraiAwal / Mathf.Max(1f, DurasiBateraiDetik);
		float pengali = SedangBerlari ? PengaliLari : 1.0f;

		BateraiSekarang = Mathf.Max(0f, BateraiSekarang - lajuDasar * pengali * (float)delta);

		// Kirim pembaruan HUD secara berkala agar tidak membanjiri sinyal tiap frame
		_waktuUpdateHudBaterai += (float)delta;
		if (_waktuUpdateHudBaterai >= 0.15f || (!_sudahPeringatanKritis && ApakahBateraiKritis) || BateraiSekarang <= 0f)
		{
			_waktuUpdateHudBaterai = 0f;
			EmitSignal(SignalName.BateraiBerubah, BateraiSekarang, ApakahBateraiKritis);
		}

		// Cetak log singkat ke Output setiap baterai turun 0.5% agar mudah diuji
		if (_bateraiTerakhirDicetak - BateraiSekarang >= 0.5f && BateraiSekarang > 0f)
		{
			_bateraiTerakhirDicetak = BateraiSekarang;
			GD.Print($"[BATERAI] Tersisa: {BateraiSekarang:0.0}%");
		}

		// Peringatan saat baterai mulai masuk kondisi kritis (< 1%) dan pengulangan berkala
		if (!_sudahPeringatanKritis && ApakahBateraiKritis)
		{
			_sudahPeringatanKritis = true;
			_waktuJedaKritis = 0f;
			TampilkanPesan("PERINGATAN: Baterai laptop kritis (di bawah 1%)! Segera cari stopkontak!");
			PutarSuaraKritis();
		}
		else if (_sudahPeringatanKritis && ApakahBateraiKritis && JedaPeringatanKritisDetik > 0f)
		{
			_waktuJedaKritis += (float)delta;
			if (_waktuJedaKritis >= JedaPeringatanKritisDetik)
			{
				_waktuJedaKritis = 0f;
				PutarSuaraKritis();
			}
		}

		// Jika baterai habis (0%), picu kondisi kalah
		if (BateraiSekarang <= 0f)
		{
			PicuKalah();
		}
	}

	// Dipanggil otomatis saat Player masuk ke Main.tscn
	public void MulaiPermainan()
	{
		ResetPermainan();
		PermainanAktif = true;
		Input.MouseMode = Input.MouseModeEnum.Captured;
		GD.Print($"[MULAI] Permainan dimulai! Baterai: {BateraiSekarang:0.0}%");
	}

	// Dipanggil saat kembali ke Menu Utama agar baterai berhenti berkurang
	public void HentikanPermainan()
	{
		PermainanAktif = false;
		SedangPause = false;
		SedangBerlari = false;
		HentikanSuaraKritis();
		GetTree().Paused = false;
		Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	// Mengubah status Pause (buka atau tutup)
	public void TogglePause()
	{
		SetPause(!SedangPause);
	}

	public void SetPause(bool pause)
	{
		if (!PermainanAktif || PermainanSelesai)
			return;

		SedangPause = pause;
		if (pause)
			HentikanSuaraKritis();
		GetTree().Paused = pause;
		Input.MouseMode = pause ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
		EmitSignal(SignalName.StatusPauseBerubah, SedangPause);
		GD.Print(SedangPause ? "[PAUSE] Permainan dijeda." : "[PAUSE] Permainan dilanjutkan.");
	}

	// Dipanggil saat pemain memeriksa 1 stopkontak mati yang belum pernah diperiksa
	public void CatatStopkontakMati(bool hitungKeProgres = true, string namaArea = "")
	{
		if (PermainanSelesai)
			return;

		// Stopkontak mati di dalam perpustakaan (Stopkontak 14) tidak perlu menambah target 13/13
		if (!hitungKeProgres)
		{
			TampilkanPesan("Yah, stopkontak di perpustakaan ini juga mati!");
			return;
		}

		if (JumlahStopkontakDiperiksa < TargetStopkontak)
		{
			JumlahStopkontakDiperiksa++;
			if (!string.IsNullOrEmpty(namaArea) && _targetPerArea.TryGetValue(namaArea, out int targetArea))
			{
				int sekarang = _progresPerArea.GetValueOrDefault(namaArea, 0);
				_progresPerArea[namaArea] = Mathf.Min(targetArea, sekarang + 1);
			}

			EmitSignal(SignalName.ProgresBerubah, JumlahStopkontakDiperiksa, TargetStopkontak);
			TampilkanPesan($"Stopkontak mati! Progres: {JumlahStopkontakDiperiksa}/{TargetStopkontak}");

			// Jika sudah 13/13, langsung buka kunci pintu perpustakaan
			if (JumlahStopkontakDiperiksa >= TargetStopkontak && !ApakahPintuPerpusTerbuka)
			{
				ApakahPintuPerpusTerbuka = true;
				EmitSignal(SignalName.PintuPerpustakaanTerbuka);
				TampilkanPesan("Semua 13 stopkontak sudah diperiksa! Pintu Perpustakaan kini terbuka!");
			}
		}
	}

	public int AmbilProgresArea(string namaArea) => _progresPerArea.GetValueOrDefault(namaArea, 0);

	public int AmbilTargetArea(string namaArea) => _targetPerArea.GetValueOrDefault(namaArea, 0);

	public float HitungSisaWaktuDetik()
	{
		if (BateraiAwal <= 0f)
			return 0f;

		return Mathf.Max(0f, (BateraiSekarang / BateraiAwal) * DurasiBateraiDetik);
	}

	// Menghitung berapa stopkontak lagi yang belum diperiksa
	public int SisaStopkontak()
	{
		return Mathf.Max(0, TargetStopkontak - JumlahStopkontakDiperiksa);
	}

	// Mengirim pesan status ke Output dan HUD
	public void TampilkanPesan(string teks)
	{
		GD.Print("[INFO] " + teks);
		EmitSignal(SignalName.PesanMuncul, teks);
	}

	// Dipanggil saat pemain berhasil memakai stopkontak aktif (Stopkontak 15)
	public void PicuMenang()
	{
		if (PermainanSelesai)
			return;

		PermainanSelesai = true;
		PermainanAktif = false;
		SedangPause = false;
		SedangBerlari = false;
		GetTree().Paused = false;
		Input.MouseMode = Input.MouseModeEnum.Visible;

		HentikanSuaraKritis();
		PerbaruiRekorJikaLebihBaik();
		TampilkanPesan("BERHASIL! Laptop sedang mengisi daya — kamu MENANG!");
		EmitSignal(SignalName.PermainanMenang);
	}

	// Dipanggil otomatis saat baterai laptop mencapai 0%
	public void PicuKalah()
	{
		if (PermainanSelesai)
			return;

		PermainanSelesai = true;
		PermainanAktif = false;
		SedangPause = false;
		SedangBerlari = false;
		BateraiSekarang = 0f;
		HentikanSuaraKritis();
		GetTree().Paused = false;
		Input.MouseMode = Input.MouseModeEnum.Visible;

		TampilkanPesan("Baterai laptop habis (0%)! Kamu gagal mengumpulkan tugas tepat waktu.");
		EmitSignal(SignalName.BateraiBerubah, 0f, true);
		EmitSignal(SignalName.PermainanKalah);
	}

	// Mengembalikan semua data ke kondisi awal untuk tombol Main Lagi
	public void ResetPermainan()
	{
		JumlahStopkontakDiperiksa = 0;
		foreach (string area in UrutanArea)
			_progresPerArea[area] = 0;

		ApakahPintuPerpusTerbuka = false;
		PermainanSelesai = false;
		SedangPause = false;
		SedangBerlari = false;
		BateraiSekarang = BateraiAwal;
		WaktuBermainDetik = 0f;
		ApakahRekorBaru = false;
		_sudahPeringatanKritis = false;
		_bateraiTerakhirDicetak = BateraiAwal;
		_waktuUpdateHudBaterai = 0f;
		_waktuJedaKritis = 0f;
		HentikanSuaraKritis();
		GetTree().Paused = false;

		EmitSignal(SignalName.ProgresBerubah, JumlahStopkontakDiperiksa, TargetStopkontak);
		EmitSignal(SignalName.BateraiBerubah, BateraiSekarang, false);
		EmitSignal(SignalName.StatusPauseBerubah, false);
	}

	// Memuat rekor terbaik dari penyimpanan lokal Godot
	private void MuatRekorTerbaik()
	{
		ConfigFile berkas = new ConfigFile();
		if (berkas.Load(JalurFileRekor) != Error.Ok)
			return;

		SudahPunyaRekor = (bool)berkas.GetValue("rekor", "ada", false);
		RekorBateraiTerbaik = (float)berkas.GetValue("rekor", "baterai", 0f);
		RekorWaktuTercepat = (float)berkas.GetValue("rekor", "waktu", 0f);
	}

	// Menyimpan rekor terbaik ke penyimpanan lokal Godot
	private void SimpanRekorTerbaik()
	{
		ConfigFile berkas = new ConfigFile();
		berkas.SetValue("rekor", "ada", SudahPunyaRekor);
		berkas.SetValue("rekor", "baterai", RekorBateraiTerbaik);
		berkas.SetValue("rekor", "waktu", RekorWaktuTercepat);
		berkas.Save(JalurFileRekor);
	}

	// Membandingkan hasil kemenangan dengan rekor sebelumnya (prioritas sisa baterai, lalu waktu tercepat)
	private void PerbaruiRekorJikaLebihBaik()
	{
		bool lebihBaik = !SudahPunyaRekor
			|| BateraiSekarang > RekorBateraiTerbaik + 0.01f
			|| (Mathf.Abs(BateraiSekarang - RekorBateraiTerbaik) <= 0.01f && WaktuBermainDetik < RekorWaktuTercepat);

		ApakahRekorBaru = lebihBaik;
		if (lebihBaik)
		{
			SudahPunyaRekor = true;
			RekorBateraiTerbaik = BateraiSekarang;
			RekorWaktuTercepat = WaktuBermainDetik;
			SimpanRekorTerbaik();
		}
	}

	// Mengubah jumlah detik menjadi format mm:ss untuk tampilan HUD dan layar akhir
	public static string FormatWaktu(float totalDetik)
	{
		int detikBulat = Mathf.Max(0, Mathf.FloorToInt(totalDetik));
		int menit = detikBulat / 60;
		int detik = detikBulat % 60;
		return $"{menit:00}:{detik:00}";
	}
}
