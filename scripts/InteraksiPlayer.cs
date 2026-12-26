using Godot;

public partial class InteraksiPlayer : RayCast3D
{
	// Jarak maksimal pemain bisa memeriksa stopkontak atau pintu (dalam meter)
	[Export] public float JarakInteraksi = 2.5f;

	// Teks petunjuk interaksi yang sedang dilihat pemain (nanti dibaca oleh HUD)
	public string TeksPetunjukSekarang { get; private set; } = "";

	[Signal]
	public delegate void PetunjukBerubahEventHandler(string teksBaru);

	private Stopkontak _stopkontakDilihat;
	private PintuPerpustakaan _pintuDilihat;

	public override void _Ready()
	{
		// Aktifkan RayCast3D ke arah depan kamera (-Z) khusus untuk Layer 3 (Interactable)
		Enabled = true;
		TargetPosition = new Vector3(0f, 0f, -JarakInteraksi);
		CollisionMask = 4;
	}

	public override void _Process(double delta)
	{
		PerbaruiObjekDilihat();

		// Jika pemain menekan tombol E saat melihat stopkontak atau pintu
		if (Input.IsActionJustPressed("interact"))
		{
			if (_stopkontakDilihat != null)
				_stopkontakDilihat.Interaksi();
			else if (_pintuDilihat != null)
				_pintuDilihat.Interaksi();
		}
	}

	// Mengecek apakah pandangan tengah layar sedang mengenai Stopkontak atau Pintu
	private void PerbaruiObjekDilihat()
	{
		_stopkontakDilihat = null;
		_pintuDilihat = null;
		string teksBaru = "";

		if (IsColliding())
		{
			Node kena = GetCollider() as Node;
			if (kena != null)
			{
				_stopkontakDilihat = kena as Stopkontak ?? kena.GetParent() as Stopkontak;
				if (_stopkontakDilihat != null)
				{
					teksBaru = _stopkontakDilihat.AmbilTeksPetunjuk();
				}
				else
				{
					_pintuDilihat = kena as PintuPerpustakaan ?? kena.GetParent() as PintuPerpustakaan;
					if (_pintuDilihat != null)
						teksBaru = _pintuDilihat.AmbilTeksPetunjuk();
				}
			}
		}

		if (teksBaru != TeksPetunjukSekarang)
		{
			TeksPetunjukSekarang = teksBaru;
			EmitSignal(SignalName.PetunjukBerubah, teksBaru);
			if (!string.IsNullOrEmpty(teksBaru))
				GD.Print("[LIHAT] " + teksBaru);
		}
	}
}
