using Godot;

public partial class Stopkontak : Node3D
{
	// Centang true khusus untuk Stopkontak 15 di Perpustakaan (tujuan menang)
	[Export] public bool IsAktif = false;

	// Centang false khusus untuk Stopkontak 14 (stopkontak mati di dalam Perpustakaan)
	[Export] public bool HitungKeProgres = true;

	// Opsional: arahkan ke node Charger (khusus untuk Stopkontak 15)
	[Export] public NodePath PathCharger;

	// Opsional: isi jika ingin menentukan nama area secara manual (kosongkan untuk deteksi otomatis)
	[Export] public string NamaArea = "";

	[Export] public AudioStream SfxInteraksi;

	// Menandai apakah stopkontak ini sudah pernah diperiksa agar tidak dihitung 2 kali
	public bool SudahDiperiksa { get; private set; } = false;

	private Node3D _chargerNode;
	private AudioStreamPlayer _audioInteraksi;

	public override void _Ready()
	{
		SiapkanAreaInteraksi();
		SiapkanAudioInteraksi();

		// Jika stopkontak terhubung dengan Charger, sembunyikan dulu di awal game
		if (PathCharger != null && !PathCharger.IsEmpty)
		{
			_chargerNode = GetNodeOrNull<Node3D>(PathCharger);
			if (_chargerNode != null)
				_chargerNode.Visible = false;
		}
	}

	private void SiapkanAudioInteraksi()
	{
		_audioInteraksi = new AudioStreamPlayer();
		_audioInteraksi.Name = "AudioInteraksi";
		_audioInteraksi.Stream = SfxInteraksi ?? ResourceLoader.Load<AudioStream>("res://assets/audio/sfx_stopkontak.mp3");
		_audioInteraksi.VolumeDb = -2.0f;
		AddChild(_audioInteraksi);
	}

	// Memastikan stopkontak terdeteksi oleh RayCast3D pada Layer 3 (Interactable)
		// Membuat area deteksi otomatis pada Layer 3 (Interactable) untuk RayCast3D
	private void SiapkanAreaInteraksi()
	{
		StaticBody3D areaKlik = new StaticBody3D();
		areaKlik.Name = "AreaInteraksi";
		areaKlik.CollisionLayer = 4;
		areaKlik.CollisionMask = 0;

		Vector3 skala = Scale;
		float sx = Mathf.Max(0.1f, Mathf.Abs(skala.X));
		float sy = Mathf.Max(0.1f, Mathf.Abs(skala.Y));
		float sz = Mathf.Max(0.1f, Mathf.Abs(skala.Z));

		CollisionShape3D bentuk = new CollisionShape3D();
		bentuk.Position = new Vector3(0f, 0.45f / sy, 0f);
		bentuk.Shape = new BoxShape3D { Size = new Vector3(0.75f / sx, 1.85f / sy, 0.70f / sz) };

		areaKlik.AddChild(bentuk);
		AddChild(areaKlik);
	}

	// Teks petunjuk saat pemain mengarahkan pandangan ke stopkontak
	public string AmbilTeksPetunjuk()
	{
		if (IsAktif)
			return "[E] Colok Charger";

		if (SudahDiperiksa)
			return "Stopkontak Mati (Sudah Dicek)";

		return "[E] Periksa Stopkontak";
	}

	// Dipanggil saat pemain menekan tombol E sambil melihat stopkontak ini
	public void Interaksi()
	{
		if (GameManager.Instance == null || GameManager.Instance.PermainanSelesai)
			return;

		if (_audioInteraksi != null && _audioInteraksi.Stream != null)
			_audioInteraksi.Play();

		// Jika ini stopkontak aktif (Stopkontak 15), munculkan charger dan menangkan game
		if (IsAktif)
		{
			SudahDiperiksa = true;
			if (_chargerNode != null)
				_chargerNode.Visible = true;

			GameManager.Instance.PicuMenang();
			return;
		}

		// Jika stopkontak mati ini sudah pernah diperiksa, jangan dihitung dua kali
		if (SudahDiperiksa)
		{
			GameManager.Instance.TampilkanPesan("Stopkontak ini sudah diperiksa sebelumnya (mati).");
			return;
		}

		// Tandai sudah diperiksa, lalu laporkan ke GameManager beserta nama ruangannya
		SudahDiperiksa = true;
		GameManager.Instance.CatatStopkontakMati(HitungKeProgres, AmbilNamaArea());
	}

	private string AmbilNamaArea()
	{
		if (!string.IsNullOrEmpty(NamaArea))
			return NamaArea;

		Node induk = GetParent();
		while (induk != null)
		{
			string nama = induk.Name.ToString();
			foreach (string area in GameManager.UrutanArea)
			{
				if (nama == area)
					return area;
			}
			induk = induk.GetParent();
		}

		return "";
	}
}
