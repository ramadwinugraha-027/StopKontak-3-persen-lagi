using Godot;

public partial class NpcMahasiswa : CharacterBody3D
{
	// Jarak jalan relatif dari posisi awal NPC (cukup bedakan angka ini untuk arah & jaraknya)
	[Export] public Vector3 JarakJalan = new Vector3(6f, 0f, 0f);
	[Export] public float Kecepatan = 1.4f;
	[Export] public float JedaBerbalik = 1.0f;

	private AnimationPlayer _pemutarAnimasi;
	private Vector3 _titikA;
	private Vector3 _titikB;
	private bool _menujuB = true;
	private float _sisaJeda = 0f;
	private float _gravitasi;
	private string _animasiAktif = "";

	public override void _Ready()
	{
		// Taruh NPC di Layer 1 (World) agar bertabrakan dengan Player
		CollisionLayer |= 1;
		CollisionMask = 3;

		_gravitasi = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
		_pemutarAnimasi = FindChild("AnimationPlayer", true, false) as AnimationPlayer;
		AturLoop("idle");
		AturLoop("walk");

		// Titik A adalah posisi awal, Titik B relatif dari posisi awal
		_titikA = GlobalPosition;
		_titikB = GlobalPosition + JarakJalan;

		ArahkanBadan(_titikB - _titikA, langsung: true);
		PutarAnimasi("walk");
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;

		if (_sisaJeda > 0f)
		{
			_sisaJeda -= dt;
			Velocity = Vector3.Zero;
			PutarAnimasi("idle");
			return;
		}

		Vector3 target = _menujuB ? _titikB : _titikA;
		Vector3 selisih = target - GlobalPosition;
		selisih.Y = 0f;

		// Sampai di salah satu titik: berhenti sebentar lalu balik arah
		if (selisih.Length() <= 0.15f)
		{
			_menujuB = !_menujuB;
			_sisaJeda = JedaBerbalik;
			Velocity = Vector3.Zero;
			PutarAnimasi("idle");
			return;
		}

		Vector3 arah = selisih.Normalized();
		ArahkanBadan(arah, langsung: false, dt);

		float velY = IsOnFloor() ? 0f : Velocity.Y - _gravitasi * dt;
		Velocity = new Vector3(arah.X * Kecepatan, velY, arah.Z * Kecepatan);
		MoveAndSlide();

		// Jika menabrak Player, berhenti sebentar tanpa mendorong Player
		if (MenyentuhPemain())
		{
			_sisaJeda = 0.5f;
			PutarAnimasi("idle");
			return;
		}

		// Jika menabrak dinding/rintangan, balik arah
		if (IsOnWall())
		{
			_menujuB = !_menujuB;
			_sisaJeda = JedaBerbalik;
			PutarAnimasi("idle");
			return;
		}

		PutarAnimasi("walk");
	}

	private void ArahkanBadan(Vector3 arah, bool langsung, float dt = 0f)
	{
		arah.Y = 0f;
		if (arah.LengthSquared() <= 0.0001f)
			return;

		float sudutTarget = Mathf.Atan2(arah.X, arah.Z);
		float sudut = langsung ? sudutTarget : Mathf.LerpAngle(Rotation.Y, sudutTarget, Mathf.Min(1f, dt * 8f));
		Rotation = new Vector3(0f, sudut, 0f);
	}

	private bool MenyentuhPemain()
	{
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			if (GetSlideCollision(i).GetCollider() is Player pemain)
			{
				pemain.TanganiTabrakNpc();
				return true;
			}
		}
		return false;
	}

	private void AturLoop(string nama)
	{
		if (_pemutarAnimasi != null && _pemutarAnimasi.HasAnimation(nama))
		{
			Animation anim = _pemutarAnimasi.GetAnimation(nama);
			if (anim != null)
				anim.LoopMode = Animation.LoopModeEnum.Linear;
		}
	}

	private void PutarAnimasi(string nama)
	{
		if (_pemutarAnimasi == null || !_pemutarAnimasi.HasAnimation(nama) || _animasiAktif == nama)
			return;

		_animasiAktif = nama;
		_pemutarAnimasi.Play(nama, customBlend: 0.15);
	}
}
