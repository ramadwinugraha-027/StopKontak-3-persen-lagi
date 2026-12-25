using Godot;

public partial class PapanArah : Node3D
{
	// Pengaturan yang bisa diisi langsung dari panel Inspector Godot
	[Export] public string TeksTujuan = "";
	[Export] public bool TampilkanPanah = true;
	[Export] public bool PanahKeKiri = false;

	public override void _Ready()
	{
		AturTeks();
		AturPanah();
	}

	private void AturTeks()
	{
		Label3D teksBaru = GetNode<Label3D>("LabelTujuan");

		// Kalau TeksTujuan kosong, pakai teks asli dari model Rena ("RUANG BELAJAR")
		if (TeksTujuan == "")
		{
			teksBaru.Visible = false;
			return;
		}

		// Sembunyikan teks asli, lalu tampilkan tulisan baru
		Node3D teksAsli = (Node3D)FindChild("Teks_Ruang_Belajar", true, false);
		if (teksAsli != null)
		{
			teksAsli.Visible = false;
		}

		teksBaru.Text = TeksTujuan;
		teksBaru.Visible = true;
	}

	private void AturPanah()
	{
		Node3D batangPanah = (Node3D)FindChild("Panah_Batang", true, false);
		Node3D ujungPanah = (Node3D)FindChild("Panah_Kepala", true, false);

		// Kalau panah tidak mau ditampilkan, sembunyikan keduanya
		if (!TampilkanPanah)
		{
			if (batangPanah != null) batangPanah.Visible = false;
			if (ujungPanah != null) ujungPanah.Visible = false;
			return;
		}

		// Kalau mau menunjuk ke kiri, geser batang & putar ujung panah 180 derajat
		if (PanahKeKiri)
		{
			if (batangPanah != null)
			{
				batangPanah.Position = new Vector3(0.08f, 0f, 0f);
			}

			if (ujungPanah != null)
			{
				ujungPanah.Position = new Vector3(-ujungPanah.Position.X, ujungPanah.Position.Y, ujungPanah.Position.Z);
				ujungPanah.Rotate(Vector3.Back, Mathf.Pi);
			}
		}
	}
}
