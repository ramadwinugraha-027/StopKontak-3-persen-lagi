import os
import math
import bpy

# ==========================================================
# A-06 : Papan Arah Berdiri Indoor
# Pembuat : Rena Fiantina (251511028)
# ==========================================================

AUTO_EXPORT_GLB = True


def tentukan_path_export(nama_file):
    """Menentukan lokasi export .glb otomatis ke folder assets/models/rena/."""
    script_path = ""
    if getattr(bpy.context, "space_data", None) and getattr(bpy.context.space_data, "text", None):
        script_path = bpy.context.space_data.text.filepath
    if not script_path and "__file__" in globals():
        script_path = __file__

    if script_path:
        root_repo = os.path.abspath(os.path.join(os.path.dirname(script_path), "..", "..", ".."))
        folder_model = os.path.join(root_repo, "assets", "models", "rena")
        if os.path.isdir(folder_model):
            return os.path.join(folder_model, nama_file)

    if bpy.data.filepath:
        return bpy.path.abspath(f"//{nama_file}")
    return os.path.join(os.path.expanduser("~"), nama_file)


def bersihkan_scene():
    """Menghapus semua objek lama agar scene mulai dari kosong."""
    if bpy.context.active_object and bpy.context.active_object.mode != "OBJECT":
        bpy.ops.object.mode_set(mode="OBJECT")
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)


def buat_material(nama, warna, metallic=0.0, roughness=0.6):
    """Membuat material hangat semi-stylized (cenderung matte/lembut)."""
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
    """Memasang material ke objek."""
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    obj.color = mat.diffuse_color


def buat_kotak(nama, ukuran, lokasi, mat, parent, bevel=0.005):
    """Membuat balok dengan tepi sedikit membulat (bevel) khas semi-stylized."""
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=lokasi)
    obj = bpy.context.active_object
    obj.name = nama
    obj.scale = ukuran
    bpy.ops.object.transform_apply(scale=True)

    # Haluskan tepi kotak agar tidak tajam kaku
    if bevel > 0:
        mod = obj.modifiers.new(name="Bevel", type="BEVEL")
        mod.width = bevel
        mod.segments = 2

    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def buat_teks(nama, isi, ukuran, lokasi, mat, parent):
    """Membuat teks 3D lalu mengubahnya menjadi mesh agar terbaca di Godot."""
    bpy.ops.object.text_add(location=lokasi, rotation=(math.radians(90), 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = nama
    obj.data.body = isi
    obj.data.size = ukuran
    obj.data.extrude = 0.0025
    obj.data.align_x = "CENTER"
    obj.data.align_y = "CENTER"

    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.active_object
    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def aktifkan_tampilan_warna():
    """Mengubah tampilan Viewport Blender ke Material Preview agar warna langsung muncul."""
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"


def bangun_papan_arah():
    bersihkan_scene()

    root = bpy.data.objects.new("Papan_Arah_Root", None)
    bpy.context.scene.collection.objects.link(root)

    # 1. Palet warna Cozy Semi-Stylized (hangat & lembut)
    mat_besi_hangat = buat_material("Mat_Besi_Hangat", (0.18, 0.17, 0.16, 1.0), metallic=0.35, roughness=0.55)
    mat_kayu        = buat_material("Mat_Kayu_Hangat", (0.09, 0.05, 0.025, 1.0), metallic=0.0,  roughness=0.65)
    mat_krem        = buat_material("Mat_Papan_Krem",  (0.95, 0.91, 0.83, 1.0), metallic=0.0,  roughness=0.55)
    mat_teal        = buat_material("Mat_Teal_Kampus", (0.06, 0.16, 0.20, 1.0), metallic=0.0,  roughness=0.50)
    mat_amber       = buat_material("Mat_Panah_Amber", (0.85, 0.10, 0.10, 1.0), metallic=0.0,  roughness=0.45)

    # 2. Alas bertingkat 2 lapis + dudukan tiang (menapak pas di Z = 0)
    alas_bawah = buat_kotak("Alas_Besi",     (0.52, 0.30, 0.028), (0.0, 0.0, 0.014), mat_besi_hangat, root, bevel=0.005)
    alas_kayu  = buat_kotak("Alas_Kayu",     (0.44, 0.24, 0.026), (0.0, 0.0, 0.041), mat_kayu,        root, bevel=0.006)
    dudukan    = buat_kotak("Dudukan_Tiang", (0.11, 0.09, 0.040), (0.0, 0.0, 0.074), mat_besi_hangat, root, bevel=0.006)

    # 3. Tiang kayu tengah (nempel dari Z = 0.08 sampai bawah bingkai Z = 0.98)
    tiang = buat_kotak("Tiang_Tengah", (0.055, 0.040, 0.90), (0.0, 0.0, 0.53), mat_kayu, root, bevel=0.006)

    # 4. Papan utama (bingkai kayu hangat + papan krem + header teal)
    bingkai = buat_kotak("Bingkai_Kayu", (0.78, 0.046, 0.48), (0.0,  0.000, 1.21),  mat_kayu, root, bevel=0.008)
    papan   = buat_kotak("Papan_Krem",   (0.71, 0.036, 0.41), (0.0, -0.009, 1.21),  mat_krem, root, bevel=0.004)
    header  = buat_kotak("Header_Teal",  (0.71, 0.036, 0.11), (0.0, -0.011, 1.360), mat_teal, root, bevel=0.004)

    # 5. Teks judul & tujuan
    teks_header = buat_teks("Teks_Header",        "PETUNJUK ARAH", 0.044, (0.0, -0.030, 1.360), mat_krem, root)
    teks_utama  = buat_teks("Teks_Ruang_Belajar", "RUANG BELAJAR", 0.064, (0.0, -0.028, 1.235), mat_teal, root)

    # 6. Panah arah ke kanan warna amber hangat
    panah_batang = buat_kotak("Panah_Batang", (0.24, 0.008, 0.038), (-0.04, -0.029, 1.105), mat_amber, root, bevel=0.002)

    bpy.ops.mesh.primitive_cylinder_add(
        vertices=3,
        radius=0.062,
        depth=0.008,
        location=(0.11, -0.029, 1.105),
        rotation=(math.radians(90), math.radians(90), 0.0)
    )
    panah_kepala = bpy.context.active_object
    panah_kepala.name = "Panah_Kepala"
    pasang_material(panah_kepala, mat_amber)
    panah_kepala.parent = root

    # 7. Pilih semua bagian & aktifkan warna di Viewport
    bpy.ops.object.select_all(action="DESELECT")
    semua_objek = [
        root, alas_bawah, alas_kayu, dudukan, tiang,
        bingkai, papan, header,
        teks_header, teks_utama, panah_batang, panah_kepala
    ]
    for obj in semua_objek:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root

    aktifkan_tampilan_warna()

    # 8. Export otomatis ke format .glb
    if AUTO_EXPORT_GLB:
        export_path = tentukan_path_export("papan_arah.glb")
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
    bangun_papan_arah()