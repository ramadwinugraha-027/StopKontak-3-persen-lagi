import os
import math
import bpy

# ==========================================================
# A-07 : Rak Buku — (Ruang Belajar)
# Pembuat : Rena Fiantina (251511028)
# ==========================================================

AUTO_EXPORT_GLB = True


def tentukan_path_export(nama_file):
    """Menentukan alamat folder tujuan untuk menyimpan file .glb"""
    script_path = ""
    if getattr(bpy.context, "space_data", None) and getattr(bpy.context.space_data, "text", None):
        script_path = bpy.context.space_data.text.filepath
    if not script_path and "__file__" in globals():
        script_path = __file__

    # Jika script berada di dalam repo (tools/blender/rena/),
    # naik 3 folder ke root repo lalu arahkan ke assets/models/rena/
    if script_path:
        root_repo = os.path.abspath(os.path.join(os.path.dirname(script_path), "..", "..", ".."))
        folder_model = os.path.join(root_repo, "assets", "models", "rena")
        if os.path.isdir(folder_model):
            return os.path.join(folder_model, nama_file)

    if bpy.data.filepath:
        return bpy.path.abspath(f"//{nama_file}")
    return os.path.join(os.path.expanduser("~"), nama_file)


def bersihkan_scene():
    """Menghapus semua objek lama di blender"""
    if bpy.context.active_object and bpy.context.active_object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action="SELECT")      # pilih semua objek discene
    bpy.ops.object.delete()                         # hapus semua objek yang dipilih


def buat_material(nama, warna, metallic=0.0, roughness=0.65):
    """Membuuat material baru dengan warna tertentu"""
    mat = bpy.data.materials.new(name=nama)     # buat material baru
    mat.use_nodes = True
    mat.diffuse_color = warna

    bsdf = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if bsdf:
        bsdf.inputs['Base Color'].default_value = warna     # warna dasar objek
        bsdf.inputs['Metallic'].default_value = metallic
        bsdf.inputs['Roughness'].default_value = roughness
    return mat


def pasang_material(obj, mat):
    """Memasang material ke objek"""
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    obj.color = mat.diffuse_color


def buat_kotak(nama, ukuran, lokasi, mat, parent, bevel=0.005, rotasi_y=0.0):
    """Membuat balok 3D dengan sudut agak tumpul (bevel)
        - ukuran   : (lebar X, tebal Y, tinggi Z) dalam satuan meter
        - lokasi   : (posisi X, posisi Y, posisi Z) titik tengah kotak
        - bevel    : besar kelengkungan pinggiran kotak (dalam meter)
        - rotasi_y : kemiringan kiri/kanan dalam derajat (dipakai untuk buku miring)
    """
    bpy.ops.mesh.primitive_cube_add(size=1, location=lokasi)
    obj = bpy.context.active_object
    obj.name = nama
    obj.scale = ukuran
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

    # jika ada sudut miring, putar objek pada sumbu Y
    if rotasi_y != 0.0:
        obj.rotation_euler = (0.0, math.radians(rotasi_y), 0.0)

    # tambahkan modifier bevel supaya sudut kotak tidak tajam
    if bevel > 0:
        mod = obj.modifiers.new(name="Bevel", type="BEVEL")
        mod.width = bevel
        mod.segments = 2

    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def aktifkan_tampilan_warna():
    """Otomatis ubah mode tampilan 3D Viewport ke Material Preview supaya warna langsung kelihatan."""
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"


def bangun_rak_buku():
    """Fungsi utama untuk menyusun seluruh bagian rak buku dari nol sampai export .glb."""
    bersihkan_scene()
    root = bpy.data.objects.new("Rak_Buku_Root", None)
    bpy.context.scene.collection.objects.link(root)
    semua_objek = [root]

    # 1. Palet warna Cozy Semi-Stylized (serasi dengan papan_arah)
    mat_kayu       = buat_material("Mat_Kayu_Oak",    (0.48, 0.30, 0.16, 1.0), roughness=0.65)      # kayu utama
    mat_kayu_gelap = buat_material("Mat_Kayu_Walnut", (0.30, 0.19, 0.11, 1.0), roughness=0.70)      # kayu gelap belakang & alas

    # Warna-warna sampul buku
    mat_merah   = buat_material("Mat_Buku_Terracotta", (0.72, 0.26, 0.20, 1.0), roughness=0.60)
    mat_teal    = buat_material("Mat_Buku_Teal",       (0.14, 0.36, 0.42, 1.0), roughness=0.60)
    mat_mustard = buat_material("Mat_Buku_Mustard",    (0.84, 0.62, 0.18, 1.0), roughness=0.60)
    mat_sage    = buat_material("Mat_Buku_Sage",       (0.30, 0.48, 0.34, 1.0), roughness=0.60)
    mat_krem    = buat_material("Mat_Buku_Krem",       (0.92, 0.87, 0.76, 1.0), roughness=0.60)
    mat_kopi    = buat_material("Mat_Buku_Kopi",       (0.36, 0.22, 0.16, 1.0), roughness=0.60)

    # 2. Rangka utama rak buku (menapak pas di lantai Z = 0, menghadap depan -Y, Total lebar 1.0 m, tinggi 1.66 m)
    semua_objek.append(buat_kotak("Plint_Bawah",    (0.94, 0.32, 0.08), ( 0.00,  0.000, 0.04), mat_kayu_gelap, root, bevel=0.005))
    semua_objek.append(buat_kotak("Sisi_Kiri",      (0.04, 0.36, 1.54), (-0.48,  0.000, 0.85), mat_kayu,       root, bevel=0.006))
    semua_objek.append(buat_kotak("Sisi_Kanan",     (0.04, 0.36, 1.54), ( 0.48,  0.000, 0.85), mat_kayu,       root, bevel=0.006))
    semua_objek.append(buat_kotak("Papan_Belakang", (0.94, 0.02, 1.54), ( 0.00,  0.165, 0.85), mat_kayu_gelap, root, bevel=0.003))
    semua_objek.append(buat_kotak("Papan_Atas",     (1.04, 0.39, 0.04), ( 0.00, -0.005, 1.64), mat_kayu,       root, bevel=0.007))

    # 3. Empat tingkat papan rak (permukaan atasnya di Z = 0.11, 0.50, 0.89, 1.28)
    tinggi_rak = [0.095, 0.485, 0.875, 1.265]
    for i, z_rak in enumerate(tinggi_rak, start=1):
        semua_objek.append(
            buat_kotak(f"Papan_Rak_{i}", (0.92, 0.33, 0.03), (0.0, -0.005, z_rak), mat_kayu, root, bevel=0.004)
        )

    # 4. Deretan buku berdiri (format: x, z_alas, tebal, dalam, tinggi, material, miring_deg)
    daftar_buku_berdiri = [
        # --- Rak 4 (paling atas, z_alas = 1.28) : 12 berdiri + 1 miring ---
        (-0.420, 1.28, 0.044, 0.21, 0.25, mat_teal,    0.0),
        (-0.375, 1.28, 0.042, 0.19, 0.22, mat_krem,    0.0),
        (-0.328, 1.28, 0.048, 0.22, 0.27, mat_merah,   0.0),
        (-0.280, 1.28, 0.044, 0.20, 0.23, mat_mustard, 0.0),
        (-0.234, 1.28, 0.044, 0.21, 0.26, mat_sage,    0.0),
        (-0.189, 1.28, 0.042, 0.19, 0.21, mat_kopi,    0.0),
        (-0.142, 1.28, 0.048, 0.21, 0.25, mat_teal,    0.0),
        (-0.095, 1.28, 0.042, 0.22, 0.28, mat_merah,   0.0),
        (-0.049, 1.28, 0.046, 0.20, 0.23, mat_krem,    0.0),
        (-0.002, 1.28, 0.044, 0.21, 0.26, mat_sage,    0.0),
        ( 0.043, 1.28, 0.042, 0.20, 0.22, mat_mustard, 0.0),
        ( 0.088, 1.28, 0.044, 0.21, 0.24, mat_kopi,    0.0),

        # --- Rak 3 (z_alas = 0.89) : 12 buku berdiri di kanan ---
        (-0.130, 0.89, 0.046, 0.21, 0.26, mat_sage,    0.0),
        (-0.084, 0.89, 0.042, 0.20, 0.23, mat_mustard, 0.0),
        (-0.038, 0.89, 0.046, 0.22, 0.28, mat_kopi,    0.0),
        ( 0.009, 0.89, 0.044, 0.20, 0.24, mat_krem,    0.0),
        ( 0.055, 0.89, 0.044, 0.21, 0.27, mat_merah,   0.0),
        ( 0.100, 0.89, 0.042, 0.19, 0.22, mat_teal,    0.0),
        ( 0.146, 0.89, 0.046, 0.21, 0.26, mat_mustard, 0.0),
        ( 0.193, 0.89, 0.044, 0.20, 0.24, mat_sage,    0.0),
        ( 0.240, 0.89, 0.046, 0.22, 0.28, mat_kopi,    0.0),
        ( 0.287, 0.89, 0.044, 0.20, 0.23, mat_krem,    0.0),
        ( 0.335, 0.89, 0.048, 0.21, 0.26, mat_merah,   0.0),
        ( 0.386, 0.89, 0.050, 0.22, 0.29, mat_teal,    0.0),

        # --- Rak 2 (z_alas = 0.50) : 10 berdiri + 1 miring + 5 binder tebal kampus ---
        (-0.420, 0.50, 0.046, 0.21, 0.26, mat_merah,   0.0),
        (-0.374, 0.50, 0.042, 0.20, 0.23, mat_krem,    0.0),
        (-0.328, 0.50, 0.046, 0.21, 0.25, mat_teal,    0.0),
        (-0.282, 0.50, 0.042, 0.19, 0.21, mat_mustard, 0.0),
        (-0.236, 0.50, 0.046, 0.22, 0.27, mat_sage,    0.0),
        (-0.190, 0.50, 0.042, 0.20, 0.24, mat_kopi,    0.0),
        (-0.144, 0.50, 0.046, 0.22, 0.28, mat_teal,    0.0),
        (-0.098, 0.50, 0.042, 0.20, 0.22, mat_merah,   0.0),
        (-0.052, 0.50, 0.046, 0.21, 0.26, mat_krem,    0.0),
        (-0.006, 0.50, 0.042, 0.20, 0.24, mat_sage,    0.0),
        ( 0.068, 0.50, 0.042, 0.20, 0.23, mat_mustard,-16.0),  # Buku miring bersandar
        ( 0.175, 0.50, 0.055, 0.23, 0.28, mat_teal,    0.0),   # 5 binder/modul kuliah tebal
        ( 0.235, 0.50, 0.055, 0.23, 0.28, mat_kopi,    0.0),
        ( 0.295, 0.50, 0.055, 0.23, 0.27, mat_sage,    0.0),
        ( 0.355, 0.50, 0.055, 0.23, 0.28, mat_merah,   0.0),
        ( 0.415, 0.50, 0.055, 0.23, 0.27, mat_mustard, 0.0),

        # --- Rak 1 (paling bawah, z_alas = 0.11) : 11 buku referensi besar ---
        (-0.110, 0.11, 0.048, 0.22, 0.28, mat_kopi,    0.0),
        (-0.060, 0.11, 0.046, 0.21, 0.26, mat_merah,   0.0),
        (-0.011, 0.11, 0.048, 0.22, 0.29, mat_teal,    0.0),
        ( 0.038, 0.11, 0.046, 0.21, 0.27, mat_mustard, 0.0),
        ( 0.087, 0.11, 0.048, 0.22, 0.30, mat_krem,    0.0),
        ( 0.136, 0.11, 0.046, 0.21, 0.26, mat_sage,    0.0),
        ( 0.185, 0.11, 0.048, 0.22, 0.28, mat_kopi,    0.0),
        ( 0.234, 0.11, 0.046, 0.22, 0.29, mat_merah,   0.0),
        ( 0.283, 0.11, 0.048, 0.21, 0.27, mat_teal,    0.0),
        ( 0.332, 0.11, 0.046, 0.22, 0.28, mat_mustard, 0.0),
        ( 0.382, 0.11, 0.050, 0.22, 0.29, mat_krem,    0.0),
        (-0.190, 0.11, 0.042, 0.20, 0.23, mat_teal,   16.0), # Buku miring bersandar ke kanan
    ]

    for idx, (x, z_alas, tebal, dalam, tinggi, mat, miring) in enumerate(daftar_buku_berdiri, start=1):
        rad = math.radians(abs(miring))
        z_pusat = z_alas + (tinggi / 2.0) * math.cos(rad) + (tebal / 2.0) * math.sin(rad)
        semua_objek.append(
            buat_kotak(f"Buku_{idx:02d}", (tebal, dalam, tinggi), (x, 0.01, z_pusat), mat, root, bevel=0.003, rotasi_y=miring)
        )

    # 5. Tumpukan buku tidur (di Rak 4 kanan, Rak 3 kiri, dan Rak 1 kiri)
    tumpukan_tidur = [
        # Rak 4 kanan (z_alas = 1.28)
        ("Buku_Tidur_01", (0.19, 0.17, 0.040), ( 0.34, 0.00, 1.300), mat_sage),
        ("Buku_Tidur_02", (0.18, 0.16, 0.038), ( 0.34, 0.01, 1.339), mat_krem),
        ("Buku_Tidur_03", (0.16, 0.15, 0.036), ( 0.35, 0.00, 1.376), mat_teal),
        # Rak 3 kiri (z_alas = 0.89)
        ("Buku_Tidur_04", (0.18, 0.19, 0.042), (-0.35, 0.00, 0.911), mat_merah),
        ("Buku_Tidur_05", (0.17, 0.18, 0.038), (-0.35, 0.01, 0.951), mat_krem),
        ("Buku_Tidur_06", (0.16, 0.17, 0.036), (-0.34, 0.00, 0.988), mat_teal),
        ("Buku_Tidur_07", (0.15, 0.16, 0.036), (-0.35, 0.01, 1.024), mat_mustard),
        # Rak 1 kiri (z_alas = 0.11)
        ("Buku_Tidur_08", (0.18, 0.21, 0.046), (-0.36, 0.00, 0.133), mat_sage),
        ("Buku_Tidur_09", (0.17, 0.19, 0.042), (-0.36, 0.01, 0.177), mat_mustard),
        ("Buku_Tidur_10", (0.16, 0.18, 0.040), (-0.35, 0.00, 0.218), mat_merah),
        ("Buku_Tidur_11", (0.15, 0.17, 0.038), (-0.36, 0.01, 0.257), mat_krem),    ]
    
    # Loop ini yang membuat semua buku tidur muncul di 3D
    for nama, ukuran, lokasi, mat in tumpukan_tidur:
        semua_objek.append(buat_kotak(nama, ukuran, lokasi, mat, root, bevel=0.003))
    
    # 6. Pilih semua bagian & aktifkan warna di Viewport
    bpy.ops.object.select_all(action="DESELECT")
    for obj in semua_objek:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root

    aktifkan_tampilan_warna()

    # 7. Export otomatis ke format .glb
    if AUTO_EXPORT_GLB:
        export_path = tentukan_path_export("rak_buku.glb")
        os.makedirs(os.path.dirname(os.path.abspath(export_path)), exist_ok=True)
        bpy.ops.export_scene.gltf(
            filepath=export_path,
            export_format="GLB",
            use_selection=True,
            export_apply=True,
            export_materials="EXPORT"
        )
        print(f"Berhasil export GLB ke: {export_path}")


if __name__ == "__main__":
    bangun_rak_buku()