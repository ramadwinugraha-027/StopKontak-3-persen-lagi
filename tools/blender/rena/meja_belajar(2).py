import os   # Untuk mengatur alamat folder tujuan export .glb
import bpy  # Modul utama Blender Python untuk membuat objek 3D

# Meja Belajar 2 (Meja Siswa Tanpa Laci — serasi dengan meja_dosen)
# Pembuat : Rena Fiantina (251511028)

AUTO_EXPORT_GLB = True


def tentukan_path_export(nama_file):
    """Menentukan lokasi export .glb otomatis ke folder assets/models/rena/."""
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


def buat_material(nama, warna, metallic=0.0, roughness=0.55):
    """Membuat material warna permukaan objek."""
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
    """Memasang material ke objek 3D."""
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    obj.color = mat.diffuse_color


def buat_kotak(nama, ukuran, lokasi, mat, parent, bevel=0.003):
    """Membuat balok 3D dengan tepi sedikit tumpul (bevel)."""
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=lokasi)
    obj = bpy.context.active_object
    obj.name = nama
    obj.scale = ukuran
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

    if bevel > 0.0:
        mod = obj.modifiers.new(name="Bevel", type="BEVEL")
        mod.width = bevel
        mod.segments = 2

    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def aktifkan_tampilan_warna():
    """Mengubah 3D Viewport ke Material Preview agar warna langsung terlihat."""
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"


def bangun_meja_belajar_2():
    """Menyusun meja siswa tanpa laci (1.2 m x 0.6 m x 0.75 m) mirip meja_dosen."""
    bersihkan_scene()

    # Induk utama di (0, 0, 0) supaya seluruh bagian menyatu saat diimport ke Godot
    root = bpy.data.objects.new("Meja_Belajar_2_Root", None)
    bpy.context.scene.collection.objects.link(root)
    semua_objek = [root]

    # 1. Material (kayu terang kekuningan + rangka besi abu gelap seperti meja_dosen)
    mat_kayu = buat_material("Mat_Kayu_Meja", (0.82, 0.62, 0.36, 1.0), metallic=0.0,  roughness=0.55)
    mat_besi = buat_material("Mat_Besi_Kaki", (0.18, 0.20, 0.22, 1.0), metallic=0.35, roughness=0.45)

    # 2. Papan meja atas (permukaan atas tepat di Z = 0.75 m)
    semua_objek.append(buat_kotak("Papan_Meja", (1.20, 0.60, 0.04), (0.0, 0.0, 0.73), mat_kayu, root, bevel=0.004))

    # 3. Papan penutup depan/kolong (di sisi +Y, sama seperti meja_dosen)
    semua_objek.append(buat_kotak("Papan_Depan", (1.04, 0.022, 0.30), (0.0, 0.24, 0.56), mat_kayu, root, bevel=0.003))

    # 4. Empat kaki besi (menapak pas di lantai Z = 0 sampai bawah papan meja Z = 0.71)
    posisi_kaki = [
        ("Kaki_Kiri_Depan",     (-0.54, -0.24, 0.355)),
        ("Kaki_Kiri_Belakang",  (-0.54,  0.24, 0.355)),
        ("Kaki_Kanan_Depan",    ( 0.54, -0.24, 0.355)),
        ("Kaki_Kanan_Belakang", ( 0.54,  0.24, 0.355)),
    ]
    for nama, pos in posisi_kaki:
        semua_objek.append(buat_kotak(nama, (0.045, 0.045, 0.71), pos, mat_besi, root, bevel=0.002))

    # 5. Palang besi samping bawah (di tinggi Z = 0.14 m, sama seperti meja_dosen)
    semua_objek.append(buat_kotak("Palang_Bawah_Kiri",  (0.035, 0.48, 0.035), (-0.54, 0.0, 0.14), mat_besi, root, bevel=0.002))
    semua_objek.append(buat_kotak("Palang_Bawah_Kanan", (0.035, 0.48, 0.035), ( 0.54, 0.0, 0.14), mat_besi, root, bevel=0.002))

    # 6. Rangka besi tipis penopang tepat di bawah papan meja
    semua_objek.append(buat_kotak("Palang_Atas_Kiri",  (0.035, 0.48, 0.035), (-0.54,  0.00, 0.692), mat_besi, root, bevel=0.002))
    semua_objek.append(buat_kotak("Palang_Atas_Kanan", (0.035, 0.48, 0.035), ( 0.54,  0.00, 0.692), mat_besi, root, bevel=0.002))
    semua_objek.append(buat_kotak("Palang_Atas_Depan", (1.08, 0.035, 0.035), ( 0.00, -0.24, 0.692), mat_besi, root, bevel=0.002))

    # 7. Pilih semua bagian & aktifkan warna di Viewport
    bpy.ops.object.select_all(action="DESELECT")
    for obj in semua_objek:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root

    aktifkan_tampilan_warna()

    # 8. Export otomatis ke assets/models/rena/meja_belajar_2.glb
    if AUTO_EXPORT_GLB:
        export_path = tentukan_path_export("meja_belajar_2.glb")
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
    bangun_meja_belajar_2()