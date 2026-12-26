using Godot;

public partial class Player : CharacterBody3D
{
	[Export] public float KecepatanJalan = 4.5f;
	[Export] public float KecepatanLari = 7.2f;
	[Export] public float KekuatanLompat = 4.8f;
	[Export] public float SensitivitasMouse = 0.002f;

	private Node3D _kepala;
	private float _gravitasi;
	private float _sudutKamera = 0f;

	public override void _Ready()
	{
		_kepala = GetNode<Node3D>("Kepala");
		_gravitasi = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

		// Mulai permainan dan baterai otomatis saat Player masuk ke Main.tscn
		if (GameManager.Instance != null)
			GameManager.Instance.MulaiPermainan();
		else
			Input.MouseMode = Input.MouseModeEnum.Captured;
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
		// Hentikan pergerakan pemain jika sedang Pause atau permainan sudah selesai
		if (GameManager.Instance != null && (GameManager.Instance.SedangPause || GameManager.Instance.PermainanSelesai))
		{
			Velocity = Vector3.Zero;
			return;
		}

		Vector3 kecepatan = Velocity;

		// Terapkan gravitasi saat di udara
		if (!IsOnFloor())
			kecepatan.Y -= _gravitasi * (float)delta;

		// Lompat saat menyentuh lantai
		if (Input.IsActionJustPressed("jump") && IsOnFloor())
			kecepatan.Y = KekuatanLompat;

		// Ambil input arah WASD
		Vector2 inputArah = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
		Vector3 arah = (Transform.Basis * new Vector3(inputArah.X, 0f, inputArah.Y)).Normalized();

		bool sedangLari = Input.IsActionPressed("sprint") && arah != Vector3.Zero;
		float kecepatanGerak = sedangLari ? KecepatanLari : KecepatanJalan;

		// Laporkan status berlari ke GameManager untuk pengurangan baterai tambahan
		if (GameManager.Instance != null)
			GameManager.Instance.SedangBerlari = sedangLari;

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

		Velocity = kecepatan;
		MoveAndSlide();
	}
}
