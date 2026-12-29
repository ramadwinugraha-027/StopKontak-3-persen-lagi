using Godot;

public partial class Player : CharacterBody3D
{
	[Export] public float KecepatanJalan = 3.8f;
	[Export] public float KecepatanLari = 6.0f;
	[Export] public float KekuatanLompat = 4.8f;
	[Export] public float SensitivitasMouse = 0.002f;

	// Aset audio jalan, lari, dan lompat (tarik dari assets/audio/ di Inspector)
	[ExportGroup("Audio Gerakan")]
	[Export] public AudioStream SfxJalan;
	[Export] public AudioStream SfxLari;
	[Export] public AudioStream SfxLompat;
	[Export] public AudioStream SfxTabrakNpc;

	// Pengaturan potongan detik (isi Selesai = 0 jika ingin diputar sampai habis)
	[Export] public float JalanMulaiDetik = 0f;
	[Export] public float JalanSelesaiDetik = 0f;
	[Export] public float LariMulaiDetik = 0f;
	[Export] public float LariSelesaiDetik = 0f;
	[Export] public float LompatMulaiDetik = 0f;
	[Export] public float LompatSelesaiDetik = 0f;

	// Pengaturan volume agar seimbang dengan musik latar (BgmGame)
	// Pengaturan volume dan tempo suara agar seimbang dengan musik latar (BgmGame)
	[Export] public float VolumeLangkahDb = -6f;
	[Export] public float VolumeLompatDb = 0f;
	[Export] public float VolumeTabrakNpcDb = -2f;
	[Export] public float JedaSuaraTabrakNpc = 0.85f;
	[Export] public float KecepatanSuaraJalan = 1.25f;
	[Export] public float KecepatanSuaraLari = 1.0f;

	private Node3D _kepala;
	private float _gravitasi;
	private float _sudutKamera = 0f;

	private AudioStreamPlayer _audioJalan;
	private AudioStreamPlayer _audioLari;
	private AudioStreamPlayer _audioLompat;
	private AudioStreamPlayer _audioTabrakNpc;
	private float _sisaJedaTabrakNpc = 0f;
	private bool _sedangMenyentuhNpc = false;

	public override void _Ready()
	{
		_kepala = GetNode<Node3D>("Kepala");
		_gravitasi = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

		// Siapkan pemutar audio otomatis agar tidak perlu tambah node manual
		_audioJalan = BuatPemutarAudio("AudioJalan", SfxJalan, VolumeLangkahDb, KecepatanSuaraJalan);
		_audioLari = BuatPemutarAudio("AudioLari", SfxLari, VolumeLangkahDb, KecepatanSuaraLari);
		_audioLompat = BuatPemutarAudio("AudioLompat", SfxLompat, VolumeLompatDb, 1.0f);
		AudioStream streamTabrak = SfxTabrakNpc ?? ResourceLoader.Load<AudioStream>("res://assets/audio/sfx_tabrak_npc.mp3");
		_audioTabrakNpc = BuatPemutarAudio("AudioTabrakNpc", streamTabrak, VolumeTabrakNpcDb, 1.0f);

		// Mulai permainan dan baterai otomatis saat Player masuk ke Main.tscn
		if (GameManager.Instance != null)
			GameManager.Instance.MulaiPermainan();
		else
			Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	private AudioStreamPlayer BuatPemutarAudio(string nama, AudioStream stream, float volumeDb, float kecepatan)
	{
		AudioStreamPlayer pemutar = new AudioStreamPlayer();
		pemutar.Name = nama;
		pemutar.Stream = stream;
		pemutar.VolumeDb = volumeDb;
		pemutar.PitchScale = kecepatan;
		AddChild(pemutar);
		return pemutar;
	}

	public override void _Input(InputEvent @event)
	{
		// Jangan gerakkan kamera jika sedang Pause atau permainan sudah selesai
		if (GameManager.Instance != null && (GameManager.Instance.SedangPause || GameManager.Instance.PermainanSelesai))
			return;

		// Klik kiri di jendela game untuk mengunci kursor kembali saat bermain
		if (@event is InputEventMouseButton klikMouse && klikMouse.Pressed && klikMouse.ButtonIndex == MouseButton.Left)
		{
			if (Input.MouseMode != Input.MouseModeEnum.Captured)
				Input.MouseMode = Input.MouseModeEnum.Captured;
		}

		// Gerakkan kamera sesuai gerakan mouse
		if (@event is InputEventMouseMotion gerakanMouse && Input.MouseMode == Input.MouseModeEnum.Captured)
		{
			// Putar badan ke kiri atau kanan
			RotateY(-gerakanMouse.Relative.X * SensitivitasMouse);

			// Putar kepala ke atas atau bawah dan batasi sudutnya
			_sudutKamera = Mathf.Clamp(
				_sudutKamera - gerakanMouse.Relative.Y * SensitivitasMouse,
				Mathf.DegToRad(-80f),
				Mathf.DegToRad(80f)
			);
			_kepala.Rotation = new Vector3(_sudutKamera, 0f, 0f);
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		// Hentikan pergerakan dan suara langkah jika sedang Pause atau permainan sudah selesai
		if (GameManager.Instance != null && (GameManager.Instance.SedangPause || GameManager.Instance.PermainanSelesai))
		{
			Velocity = Vector3.Zero;
			HentikanSuaraLangkah();
			return;
		}

		Vector3 kecepatan = Velocity;

		// Terapkan gravitasi saat di udara
		if (!IsOnFloor())
			kecepatan.Y -= _gravitasi * (float)delta;

		// Lompat saat menyentuh lantai dan putar efek suara lompatan
		if (Input.IsActionJustPressed("jump") && IsOnFloor())
		{
			kecepatan.Y = KekuatanLompat;
			PutarSuaraLompat();
		}

		// Ambil input arah WASD
		Vector2 inputArah = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
		Vector3 arah = (Transform.Basis * new Vector3(inputArah.X, 0f, inputArah.Y)).Normalized();

		bool sedangLari = Input.IsActionPressed("sprint") && arah != Vector3.Zero;
		float kecepatanGerak = sedangLari ? KecepatanLari : KecepatanJalan;

		if (arah != Vector3.Zero)
		{
			kecepatan.X = arah.X * kecepatanGerak;
			kecepatan.Z = arah.Z * kecepatanGerak;
		}
		else
		{
			kecepatan.X = Mathf.MoveToward(kecepatan.X, 0f, kecepatanGerak);
			kecepatan.Z = Mathf.MoveToward(kecepatan.Z, 0f, kecepatanGerak);
		}

		if (_sisaJedaTabrakNpc > 0f)
			_sisaJedaTabrakNpc -= (float)delta;

		Vector3 posisiSebelum = GlobalPosition;
		Velocity = kecepatan;
		MoveAndSlide();

		// Ukur perpindahan horizontal nyata agar suara langkah & status lari mati saat tertahan dinding/objek
		Vector2 gerakNyataXZ = new Vector2(GlobalPosition.X - posisiSebelum.X, GlobalPosition.Z - posisiSebelum.Z);
		float kecepatanNyata = delta > 0.0 ? gerakNyataXZ.Length() / (float)delta : 0f;
		bool benarBenarBergerak = arah != Vector3.Zero && kecepatanNyata > 0.35f;

		// Laporkan status berlari ke GameManager hanya jika karakter benar-benar berpindah tempat
		if (GameManager.Instance != null)
			GameManager.Instance.SedangBerlari = sedangLari && benarBenarBergerak;

		bool menyentuhNpc = false;
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			if (GetSlideCollision(i).GetCollider() is NpcMahasiswa)
			{
				menyentuhNpc = true;
				break;
			}
		}

		if (menyentuhNpc)
			TanganiTabrakNpc();
		else
			_sedangMenyentuhNpc = false;

		// Atur efek suara jalan, lari, dan batas akhir suara lompat berdasarkan gerak nyata di lantai
		bool diTanahBergerak = IsOnFloor() && benarBenarBergerak;
		AturSuaraLoop(_audioJalan, diTanahBergerak && !sedangLari, JalanMulaiDetik, JalanSelesaiDetik);
		AturSuaraLoop(_audioLari, diTanahBergerak && sedangLari, LariMulaiDetik, LariSelesaiDetik);
		PantauBatasSuaraLompat();
	}

	private void AturSuaraLoop(AudioStreamPlayer pemutar, bool aktif, float mulai, float selesai)
	{
		if (pemutar == null || pemutar.Stream == null)
			return;

		if (aktif)
		{
			if (!pemutar.Playing)
				pemutar.Play(mulai);
			else if (selesai > mulai && pemutar.GetPlaybackPosition() >= selesai)
				pemutar.Play(mulai);
		}
		else if (pemutar.Playing)
		{
			pemutar.Stop();
		}
	}

	private void PutarSuaraLompat()
	{
		if (_audioLompat == null || _audioLompat.Stream == null)
			return;

		_audioLompat.Play(LompatMulaiDetik);
	}

	private void PantauBatasSuaraLompat()
	{
		if (_audioLompat != null && _audioLompat.Playing && LompatSelesaiDetik > LompatMulaiDetik)
		{
			if (_audioLompat.GetPlaybackPosition() >= LompatSelesaiDetik)
				_audioLompat.Stop();
		}
	}

	public void TanganiTabrakNpc()
	{
		bool kontakBaru = !_sedangMenyentuhNpc;
		_sedangMenyentuhNpc = true;

		if (kontakBaru && _sisaJedaTabrakNpc <= 0f && _audioTabrakNpc != null && _audioTabrakNpc.Stream != null)
		{
			_audioTabrakNpc.Play();
			_sisaJedaTabrakNpc = JedaSuaraTabrakNpc;
		}
	}

	private void HentikanSuaraLangkah()
	{
		if (_audioJalan != null && _audioJalan.Playing)
			_audioJalan.Stop();
		if (_audioLari != null && _audioLari.Playing)
			_audioLari.Stop();
	}
}
