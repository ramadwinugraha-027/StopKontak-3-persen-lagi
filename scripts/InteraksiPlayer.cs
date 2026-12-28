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
			Vector3 titikKena = GetCollisionPoint();
			if (kena != null)
			{
				Stopkontak kandidatStopkontak = kena as Stopkontak ?? kena.GetParent() as Stopkontak;
				if (kandidatStopkontak != null)
				{
					// Pastikan pemain berada di sisi depan stopkontak dan tidak terhalang dinding/lemari/rak
					if (ApakahDiSisiDepan(kandidatStopkontak) && !TerhalangPenghalang(titikKena, kena))
					{
						_stopkontakDilihat = kandidatStopkontak;
						teksBaru = _stopkontakDilihat.AmbilTeksPetunjuk();
					}
				}
				else
				{
					PintuPerpustakaan kandidatPintu = kena as PintuPerpustakaan ?? kena.GetParent() as PintuPerpustakaan;
					if (kandidatPintu != null && !TerhalangPenghalang(titikKena, kena))
					{
						_pintuDilihat = kandidatPintu;
						teksBaru = _pintuDilihat.AmbilTeksPetunjuk();
					}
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

	// Mengecek apakah kamera berada di sisi depan stopkontak (bukan di balik dinding)
	private bool ApakahDiSisiDepan(Stopkontak stopkontak)
	{
		Vector3 arahDepan = stopkontak.GlobalTransform.Basis.Z.Normalized();
		Vector3 arahKeKamera = GlobalPosition - stopkontak.GlobalPosition;
		return arahDepan.Dot(arahKeKamera) > 0.02f;
	}

	// Mengecek apakah ada dinding, lemari, rak, atau pintu lain di antara kamera dan objek interaksi
	private bool TerhalangPenghalang(Vector3 titikTarget, Node colliderTarget)
	{
		PhysicsDirectSpaceState3D ruangFisika = GetWorld3D()?.DirectSpaceState;
		if (ruangFisika == null)
			return false;

		Godot.Collections.Array<Rid> daftarKecuali = new();
		if (colliderTarget is CollisionObject3D objekTarget)
			daftarKecuali.Add(objekTarget.GetRid());

		Node induk = GetParent();
		while (induk != null)
		{
			if (induk is CollisionObject3D badanPemain)
			{
				daftarKecuali.Add(badanPemain.GetRid());
				break;
			}
			induk = induk.GetParent();
		}

		for (int i = 0; i < 6; i++)
		{
			PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(GlobalPosition, titikTarget, 1, daftarKecuali);
			Godot.Collections.Dictionary hasil = ruangFisika.IntersectRay(query);
			if (hasil.Count == 0)
				return false;

			Node penghalang = hasil["collider"].As<Node>();
			if (penghalang is CollisionObject3D objekPenghalang && ApakahFurniturRendah(penghalang))
			{
				// Meja dan kursi boleh dilewati pandangan agar stopkontak di balik meja belajar tetap bisa dijangkau
				daftarKecuali.Add(objekPenghalang.GetRid());
				continue;
			}

			return true;
		}

		return true;
	}

	// Membedakan meja/kursi rendah dari penghalang tinggi (dinding, lemari, rak buku)
	private bool ApakahFurniturRendah(Node node)
	{
		string namaNode = node.Name.ToString();
		string namaInduk = node.GetParent()?.Name.ToString() ?? "";
		return namaNode.StartsWith("Meja") || namaNode.StartsWith("Kursi")
			|| namaInduk.StartsWith("Meja") || namaInduk.StartsWith("Kursi");
	}
}
