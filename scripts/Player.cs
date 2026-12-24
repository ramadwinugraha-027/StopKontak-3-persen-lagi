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

		// Kunci kursor mouse agar kamera bisa digerakkan
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	public override void _Input(InputEvent @event)
	{
		// Tekan Esc untuk melepas atau mengunci kursor
		if (@event.IsActionPressed("pause"))
		{
			Input.MouseMode = Input.MouseMode == Input.MouseModeEnum.Captured
				? Input.MouseModeEnum.Visible
				: Input.MouseModeEnum.Captured;
		}

		// Klik kiri di jendela game untuk mengunci kursor kembali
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

		float kecepatanGerak = Input.IsActionPressed("sprint") ? KecepatanLari : KecepatanJalan;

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
