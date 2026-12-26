using Godot;

public partial class GameManager : Node
{
	// Menyimpan referensi tunggal GameManager agar mudah dipanggil dari script lain
	public static GameManager Instance { get; private set; }

	// Jumlah stopkontak mati di kelas dan lorong yang harus diperiksa
	public int TargetStopkontak { get; private set; } = 13;

	// Jumlah stopkontak yang sudah diperiksa pemain saat ini
	public int JumlahStopkontakDiperiksa { get; private set; } = 0;

	// Status apakah pintu perpustakaan sudah boleh terbuka
	public bool ApakahPintuPerpusTerbuka { get; private set; } = false;

	// Status apakah permainan sudah selesai (menang atau kalah)
	public bool PermainanSelesai { get; private set; } = false;

	// Sinyal untuk memberi kabar ke Pintu, HUD, dan Audio setiap ada perubahan
	[Signal]
	public delegate void ProgresBerubahEventHandler(int jumlahSekarang, int target);

	[Signal]
	public delegate void PintuPerpustakaanTerbukaEventHandler();

	[Signal]
	public delegate void PesanMunculEventHandler(string teksPesan);

	[Signal]
	public delegate void PermainanMenangEventHandler();

	public override void _Ready()
	{
		Instance = this;
	}

	// Dipanggil saat pemain memeriksa 1 stopkontak mati yang belum pernah diperiksa
	public void CatatStopkontakMati(bool hitungKeProgres = true)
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

	// Menghitung berapa stopkontak lagi yang belum diperiksa
	public int SisaStopkontak()
	{
		return Mathf.Max(0, TargetStopkontak - JumlahStopkontakDiperiksa);
	}

	// Mengirim pesan status (sementara muncul di Output Godot, nanti tampil di HUD)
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
		TampilkanPesan("BERHASIL! HP sedang mengisi daya — kamu MENANG!");
		EmitSignal(SignalName.PermainanMenang);
	}

	// Mengembalikan semua data ke kondisi awal untuk tombol Main Lagi nanti
	public void ResetPermainan()
	{
		JumlahStopkontakDiperiksa = 0;
		ApakahPintuPerpusTerbuka = false;
		PermainanSelesai = false;
		EmitSignal(SignalName.ProgresBerubah, JumlahStopkontakDiperiksa, TargetStopkontak);
	}
}
