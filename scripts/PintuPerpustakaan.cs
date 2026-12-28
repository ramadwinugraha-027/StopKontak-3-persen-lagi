using Godot;

public partial class PintuPerpustakaan : StaticBody3D
{
	// Centang true khusus untuk pintu depan Kelas 1 yang tidak bisa dibuka sampai akhir game
	[Export] public bool TerkunciPermanen = false;

	// Aset efek suara saat pintu terbuka (otomatis memakai audio pintu default jika kosong)
	[Export] public AudioStream SfxPintuTerbuka;
	[Export] public float VolumePintuDb = -7f;

	public bool SudahTerbuka { get; private set; } = false;

	private Node3D _daunPintu;
	private CollisionShape3D _collider;
	private AudioStreamPlayer _audioPintu;

	public override void _Ready()
	{
		// Pastikan pintu terdeteksi oleh World (Layer 1) dan RayCast Interactable (Layer 3)
		CollisionLayer |= 5;

		_daunPintu = FindChild("door", true, false) as Node3D;
		_collider = GetNodeOrNull<CollisionShape3D>("CollisionShape3D");

		// Siapkan pemutar suara pintu terbuka
		AudioStream streamPintu = SfxPintuTerbuka
			?? ResourceLoader.Load<AudioStream>("res://assets/audio/fletchpike-door-opening-353874.mp3");
		_audioPintu = new AudioStreamPlayer();
		_audioPintu.Name = "AudioPintuTerbuka";
		_audioPintu.Stream = streamPintu;
		_audioPintu.VolumeDb = VolumePintuDb;
		AddChild(_audioPintu);

		// Pastikan pintu selalu mulai dalam keadaan tertutup dan terkunci
		TutupPintuLangsung();

		// Khusus pintu yang bisa dibuka, dengarkan sinyal dari GameManager saat 13/13 tercapai
		if (!TerkunciPermanen && GameManager.Instance != null)
		{
			GameManager.Instance.PintuPerpustakaanTerbuka += BukaPintuOtomatis;
			CallDeferred(MethodName.SinkronkanStatusPintu);
		}
	}

	private void SinkronkanStatusPintu()
	{
		if (!TerkunciPermanen && GameManager.Instance != null && GameManager.Instance.ApakahPintuPerpusTerbuka)
			BukaPintuOtomatis();
	}

	public override void _ExitTree()
	{
		// Lepas langganan sinyal saat scene ditutup/reset agar tidak error saat Main Lagi
		if (!TerkunciPermanen && GameManager.Instance != null)
			GameManager.Instance.PintuPerpustakaanTerbuka -= BukaPintuOtomatis;
	}

	// Mengembalikan daun pintu ke posisi tertutup rapat dan menyalakan collision
	private void TutupPintuLangsung()
	{
		SudahTerbuka = false;

		if (_daunPintu != null)
		{
			_daunPintu.Position = Vector3.Zero;
			_daunPintu.RotationDegrees = Vector3.Zero;
			_daunPintu.Scale = Vector3.One;
		}

		if (_collider != null)
			_collider.Disabled = false;
	}

	// Teks petunjuk yang muncul saat pemain mengarahkan pandangan ke pintu
	public string AmbilTeksPetunjuk()
	{
		if (SudahTerbuka)
			return "";

		if (TerkunciPermanen)
			return "[E] Periksa Pintu";

		return "[E] Buka Pintu Perpustakaan";
	}

	// Dipanggil saat pemain menekan tombol E sambil menghadap pintu
	public void Interaksi()
	{
		if (SudahTerbuka || GameManager.Instance == null)
			return;

		if (TerkunciPermanen)
		{
			GameManager.Instance.TampilkanPesan("Pintu ini rusak dan terkunci permanen! Cari pintu lain di ujung lorong.");
			return;
		}

		if (GameManager.Instance.ApakahPintuPerpusTerbuka)
		{
			BukaPintuOtomatis();
			return;
		}

		int sisa = GameManager.Instance.SisaStopkontak();
		GameManager.Instance.TampilkanPesan($"Pintu Perpustakaan terkunci! Periksa {sisa} stopkontak lagi.");
	}

	// Membuka daun pintu secara halus, memutar efek suara, dan mematikan penghalang
	public void BukaPintuOtomatis()
	{
		if (SudahTerbuka || TerkunciPermanen)
			return;

		SudahTerbuka = true;

		if (_audioPintu != null && _audioPintu.Stream != null)
			_audioPintu.Play();

		if (_collider != null)
			_collider.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);

		if (_daunPintu != null)
		{
			Tween animasi = CreateTween().SetParallel(true);
			animasi.TweenProperty(_daunPintu, "position", new Vector3(-0.0725f, 0f, 0.0232f), 0.6f);
			animasi.TweenProperty(_daunPintu, "rotation_degrees", new Vector3(0f, 90f, 0f), 0.6f);
			animasi.TweenProperty(_daunPintu, "scale", new Vector3(1.4664f, 1f, 0.682f), 0.6f);
		}
	}
}
