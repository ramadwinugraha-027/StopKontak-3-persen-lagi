import os    
import math  
import bpy  

# ==========================================================
# A-08 : Meja Belajar + Bangku Menyatu
# Pembuat : Rena Fiantina (251511028)
# ==========================================================

AUTO_EXPORT_GLB = True


def tentukan_path_export(nama_file):
    """Menentukan alamat folder tujuan untuk menyimpan file .glb ke assets/models/rena/."""
    script_path = ""
    if getattr(bpy.context, "space_data", None) and getattr(bpy.context.space_data, "text", None):
        script_path = bpy.context.space_data.text.filepath
    if not script_path and "__file__" in globals():
        script_path = __file__

    if script_path:
        # Naik 3 folder dari tools/blender/rena/ ke root repo
        root_repo = os.path.abspath(os.path.join(os.path.dirname(script_path), "..", "..", ".."))
        folder_model = os.path.join(root_repo, "assets", "models", "rena")
        if os.path.isdir(folder_model):
            return os.path.join(folder_model, nama_file)

    if bpy.data.filepath:
        return bpy.path.abspath(f"//{nama_file}")
    return os.path.join(os.path.expanduser("~"), nama_file)


def bersihkan_scene():
    """Menghapus semua objek lama di Blender supaya scene mulai bersih."""
    if bpy.context.active_object and bpy.context.active_object.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)


def buat_material(nama, warna, metallic=0.0, roughness=0.65):
    """Membuat warna/bahan permukaan objek (format warna: R, G, B, Alpha 0..1)."""
    mat = bpy.data.materials.new(name=nama)
    mat.use_nodes = True
    mat.diffuse_color = warna

    bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf:
        bsdf.inputs["Base Color"].default_value = warna
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
    return mat


def pasang_material(obj, mat):
    """Memasang material ke sebuah objek 3D."""
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    obj.color = mat.diffuse_color


def buat_kotak(nama, ukuran, lokasi, mat, parent, bevel=0.005, rotasi_x=0.0, rotasi_z=0.0):
    """
    Membuat balok 3D dengan sudut agak tumpul (bevel) khas Cozy Semi-Stylized.
    - ukuran   : (lebar X, dalam Y, tinggi Z) dalam meter
    - lokasi   : (posisi X, Y, Z) titik tengah balok
    - rotasi_x : kemiringan depan/belakang dalam derajat (untuk sandaran bangku)
    - rotasi_z : putaran mendatar dalam derajat (untuk buku/pensil di atas meja)
    """
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=lokasi)
    obj = bpy.context.active_object
    obj.name = nama
    obj.scale = ukuran

    # hanya terapkan scale agar poros putaran tetap di tengah objek (tidak geser)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

    # Putar objek jika ada sudut kemiringan
    if rotasi_x != 0.0 or rotasi_z != 0.0:
        obj.rotation_euler = (math.radians(rotasi_x), 0.0, math.radians(rotasi_z))

    # Tambah Bevel agar pinggiran kayu terasa halus & cozy
    if bevel > 0:
        mod = obj.modifiers.new(name="Bevel", type="BEVEL")
        mod.width = bevel
        mod.segments = 2

    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def aktifkan_tampilan_warna():
    """Mengubah 3D Viewport ke Material Preview supaya warna langsung terlihat."""
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"


def bangun_meja_belajar():
    """Menyusun meja belajar + bangku menyatu bergaya Cozy Semi-Stylized."""
    bersihkan_scene()

    # Induk utama di (0, 0, 0) supaya seluruh meja jadi 1 kesatuan di Godot
    root = bpy.data.objects.new("Meja_Belajar_Root", None)
    bpy.context.scene.collection.objects.link(root)
    semua_objek = [root]

    # 1. PALET WARNA COZY SEMI-STYLIZED (serasi dengan rak_buku & papan_arah)
    mat_kayu_terang = buat_material("Mat_Kayu_Oak",    (0.52, 0.34, 0.19, 1.0), roughness=0.62)  # Papan meja & dudukan
    mat_kayu_gelap  = buat_material("Mat_Kayu_Walnut", (0.30, 0.19, 0.11, 1.0), roughness=0.70)  # Kaki & rangka bawah
    mat_besi        = buat_material("Mat_Besi_Baut",   (0.20, 0.19, 0.18, 1.0), metallic=0.5, roughness=0.45)
    mat_matras      = buat_material("Mat_DeskMat_Teal",(0.16, 0.36, 0.40, 1.0), roughness=0.75)  # Alas meja tipis
    mat_buku        = buat_material("Mat_Buku_Krem",   (0.93, 0.89, 0.79, 1.0), roughness=0.60)  # Buku catatan
    mat_sampul      = buat_material("Mat_Sampul_Bata", (0.72, 0.28, 0.22, 1.0), roughness=0.60)  # Sampul buku
    mat_pensil      = buat_material("Mat_Pensil_Kuning",(0.88, 0.65, 0.18, 1.0), roughness=0.50)

    # 2. EMPAT KAKI UTAMA & PALANG RANGKA BAWAH (menapak pas di lantai Z = 0)
    #    Sisi bangku ada di -Y, sisi meja ada di +Y
    # Kaki meja (tinggi 0.72 m, menopang papan meja)
    semua_objek.append(buat_kotak("Kaki_Meja_Kiri",    (0.05, 0.05, 0.72), (-0.52,  0.36, 0.36), mat_kayu_gelap, root, bevel=0.005))
    semua_objek.append(buat_kotak("Kaki_Meja_Kanan",   (0.05, 0.05, 0.72), ( 0.52,  0.36, 0.36), mat_kayu_gelap, root, bevel=0.005))
    # Kaki bangku (tinggi 0.42 m, menopang dudukan)
    semua_objek.append(buat_kotak("Kaki_Bangku_Kiri",  (0.05, 0.05, 0.42), (-0.52, -0.34, 0.21), mat_kayu_gelap, root, bevel=0.005))
    semua_objek.append(buat_kotak("Kaki_Bangku_Kanan", (0.05, 0.05, 0.42), ( 0.52, -0.34, 0.21), mat_kayu_gelap, root, bevel=0.005))

    # Palang rangka bawah keliling yang menyatukan meja dan bangku (seperti foto referensi)
    semua_objek.append(buat_kotak("Palang_Samping_Kiri",    (0.04, 0.74, 0.04), (-0.52,  0.01, 0.04), mat_kayu_gelap, root, bevel=0.004))
    semua_objek.append(buat_kotak("Palang_Samping_Kanan",   (0.04, 0.74, 0.04), ( 0.52,  0.01, 0.04), mat_kayu_gelap, root, bevel=0.004))
    semua_objek.append(buat_kotak("Palang_Depan_Meja",      (1.04, 0.04, 0.04), ( 0.00,  0.36, 0.04), mat_kayu_gelap, root, bevel=0.004))
    semua_objek.append(buat_kotak("Palang_Belakang_Bangku", (1.04, 0.04, 0.04), ( 0.00, -0.34, 0.04), mat_kayu_gelap, root, bevel=0.004))
  
    # 3. PAPAN MEJA & KOTAK KOLONG LACI TERBUKA (permukaan atas meja di Z = 0.755)
    #    Kolong di bawah Z = 0.58 dibiarkan lega untuk Stopkontak 06
    semua_objek.append(buat_kotak("Papan_Meja",      (1.16, 0.50, 0.035), ( 0.000, 0.18, 0.7375), mat_kayu_terang, root, bevel=0.007))
    semua_objek.append(buat_kotak("Kolong_Alas",     (1.04, 0.42, 0.025), ( 0.000, 0.18, 0.5925), mat_kayu_terang, root, bevel=0.004))
    semua_objek.append(buat_kotak("Kolong_Kiri",     (0.03, 0.42, 0.120), (-0.515, 0.18, 0.6600), mat_kayu_gelap,  root, bevel=0.004))
    semua_objek.append(buat_kotak("Kolong_Kanan",    (0.03, 0.42, 0.120), ( 0.515, 0.18, 0.6600), mat_kayu_gelap,  root, bevel=0.004))
    semua_objek.append(buat_kotak("Kolong_Penutup",  (1.04, 0.025, 0.120),( 0.000, 0.38, 0.6600), mat_kayu_terang, root, bevel=0.004))

    # Penyangga samping bawah kolong supaya sambungan ke kaki meja terlihat kokoh
    semua_objek.append(buat_kotak("Penyangga_Meja_Kiri",  (0.04, 0.18, 0.14), (-0.52, 0.28, 0.52), mat_kayu_gelap, root, bevel=0.005))
    semua_objek.append(buat_kotak("Penyangga_Meja_Kanan", (0.04, 0.18, 0.14), ( 0.52, 0.28, 0.52), mat_kayu_gelap, root, bevel=0.005))

    # 4. BANGKU MENYATU (2 bilah dudukan + sandaran miring 10° + 4 baut rapi)
    # Penyangga bawah dudukan yang menyambung ke tiang sandaran
    semua_objek.append(buat_kotak("Penyangga_Bangku_Kiri",  (0.04, 0.34, 0.05), (-0.52, -0.30, 0.395), mat_kayu_gelap, root, bevel=0.005))
    semua_objek.append(buat_kotak("Penyangga_Bangku_Kanan", (0.04, 0.34, 0.05), ( 0.52, -0.30, 0.395), mat_kayu_gelap, root, bevel=0.005))

    # Dua bilah papan dudukan kayu (permukaan duduk di Z = 0.452)
    semua_objek.append(buat_kotak("Dudukan_Depan",    (1.12, 0.14, 0.032), (0.0, -0.22, 0.436), mat_kayu_terang, root, bevel=0.006))
    semua_objek.append(buat_kotak("Dudukan_Belakang", (1.12, 0.14, 0.032), (0.0, -0.37, 0.436), mat_kayu_terang, root, bevel=0.006))

    # Dua tiang sandaran miring ke belakang 10 derajat
    semua_objek.append(buat_kotak("Tiang_Sandaran_Kiri",  (0.04, 0.04, 0.46), (-0.52, -0.46, 0.63), mat_kayu_gelap, root, bevel=0.005, rotasi_x=10.0))
    semua_objek.append(buat_kotak("Tiang_Sandaran_Kanan", (0.04, 0.04, 0.46), ( 0.52, -0.46, 0.63), mat_kayu_gelap, root, bevel=0.005, rotasi_x=10.0))

    # Papan sandaran punggung (menempel pas di sisi depan tiang sandaran)
    semua_objek.append(buat_kotak("Papan_Sandaran", (1.12, 0.032, 0.26), (0.0, -0.443, 0.725), mat_kayu_terang, root, bevel=0.007, rotasi_x=10.0))

    # Empat baut besi kecil di kiri & kanan sandaran (detail manis seperti referensi)
    posisi_baut = [
        (-0.51, -0.415, 0.66), (-0.51, -0.438, 0.79),
        ( 0.51, -0.415, 0.66), ( 0.51, -0.438, 0.79),
    ]
    for i, pos in enumerate(posisi_baut, start=1):
        semua_objek.append(buat_kotak(f"Baut_Sandaran_{i}", (0.016, 0.010, 0.016), pos, mat_besi, root, bevel=0.003, rotasi_x=10.0))


    # 5. AKSEN COZY DI SISI KIRI MEJA (sisi kanan kosong lega untuk Lampu Meja)
    # Desk mat tipis warna teal hangat di sisi kiri
    semua_objek.append(buat_kotak("Desk_Mat",     (0.48, 0.34, 0.006), (-0.25, 0.16, 0.758), mat_matras, root, bevel=0.002))
    # Buku catatan tertutup + lembar kertas tipis sedikit miring biar terasa alami
    semua_objek.append(buat_kotak("Buku_Sampul",  (0.19, 0.25, 0.018), (-0.30, 0.16, 0.770), mat_sampul, root, bevel=0.003, rotasi_z=8.0))
    semua_objek.append(buat_kotak("Buku_Halaman", (0.18, 0.24, 0.014), (-0.296, 0.16, 0.770), mat_buku,  root, bevel=0.002, rotasi_z=8.0))
    # Pensil kecil di samping buku
    semua_objek.append(buat_kotak("Pensil",       (0.010, 0.16, 0.010),(-0.14, 0.15, 0.766), mat_pensil, root, bevel=0.002, rotasi_z=-12.0))


    # 6. PILIH SEMUA OBJEK & AKTIFKAN TAMPILAN WARNA
    bpy.ops.object.select_all(action="DESELECT")
    for obj in semua_objek:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root

    aktifkan_tampilan_warna()

 
    # 7. EXPORT OTOMATIS KE FORMAT .GLB UNTUK GODOT
    if AUTO_EXPORT_GLB:
        export_path = tentukan_path_export("meja_belajar.glb")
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
    bangun_meja_belajar()