import os    
import math  
import bpy   

# A-10 : Charger Laptop —(Ruang Belajar)
# Pembuat : Rena Fiantina (251511028)

AUTO_EXPORT_GLB = True


def tentukan_path_export(nama_file):
    """Menentukan alamat folder tujuan export .glb ke assets/models/rena/."""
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


def buat_material(nama, warna, metallic=0.0, roughness=0.5, emission=0.0):
    """Membuat material warna (emission > 0 dipakai untuk lampu LED hijau menyala)."""
    mat = bpy.data.materials.new(name=nama)
    mat.use_nodes = True
    mat.diffuse_color = warna

    bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf:
        bsdf.inputs["Base Color"].default_value = warna
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness

        # Aktifkan efek menyala jika emission > 0
        if emission > 0.0:
            if "Emission Color" in bsdf.inputs:
                bsdf.inputs["Emission Color"].default_value = warna
            elif "Emission" in bsdf.inputs:
                bsdf.inputs["Emission"].default_value = warna
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = emission
    return mat


def pasang_material(obj, mat):
    """Memasang material ke sebuah objek 3D."""
    obj.data.materials.clear()
    obj.data.materials.append(mat)
    obj.color = mat.diffuse_color


def buat_kotak(nama, ukuran, lokasi, mat, parent, bevel=0.004):
    """Membuat balok 3D dengan sudut membulat lembut (bevel)."""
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


def buat_silinder(nama, radius, tinggi, lokasi, mat, parent, rotasi=(0.0, 0.0, 0.0), bevel=0.0):
    """Membuat silinder halus (untuk kepala colokan, pin logam, dan pelindung kabel)."""
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=28,
        radius=radius,
        depth=tinggi,
        location=lokasi,
        rotation=(math.radians(rotasi[0]), math.radians(rotasi[1]), math.radians(rotasi[2]))
    )
    obj = bpy.context.active_object
    obj.name = nama

    # Haluskan sisi lengkung silinder
    for poly in obj.data.polygons:
        poly.use_smooth = abs(poly.normal.z) < 0.5

    if bevel > 0.0:
        mod = obj.modifiers.new(name="Bevel", type="BEVEL")
        mod.width = bevel
        mod.segments = 2

    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def buat_kabel(nama, daftar_titik, radius, mat, parent):
    """Membuat kabel melengkung halus dari daftar titik (x, y, z) lalu diubah ke mesh."""
    curve_data = bpy.data.curves.new(name=nama + "_Curve", type="CURVE")
    curve_data.dimensions = "3D"
    curve_data.bevel_depth = radius       # Ketebalan kabel
    curve_data.bevel_resolution = 6       # Kehalusan penampang bulat kabel

    spline = curve_data.splines.new("NURBS")
    spline.points.add(len(daftar_titik) - 1)
    for i, (x, y, z) in enumerate(daftar_titik):
        spline.points[i].co = (x, y, z, 1.0)
    # Pastikan ujung awal & akhir kabel menempel tepat di titik pertama dan terakhir
    spline.use_endpoint_u = True

    obj = bpy.data.objects.new(nama, curve_data)
    bpy.context.scene.collection.objects.link(obj)

    # Ubah kurva menjadi mesh agar ikut terekspor rapi ke .glb
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.active_object

    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def aktifkan_tampilan_warna():
    """Mengubah 3D Viewport ke Material Preview supaya warna & LED langsung terlihat."""
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"


def bangun_charger():
    """Menyusun seluruh bagian Charger Laptop (colokan, kabel, adaptor, ujung laptop)."""
    bersihkan_scene()

    # Induk utama di (0, 0, 0) agar seluruh charger menyatu saat dipakai di Godot
    root = bpy.data.objects.new("Charger_Root", None)
    bpy.context.scene.collection.objects.link(root)
    semua_objek = [root]

    # 1. Material hitam lembut Cozy Semi-Stylized + logam perak + LED hijau
    mat_hitam   = buat_material("Mat_Hitam_Charger", (0.10, 0.10, 0.11, 1.0), metallic=0.05, roughness=0.45)
    mat_karet   = buat_material("Mat_Karet_Kabel",   (0.07, 0.07, 0.08, 1.0), metallic=0.0,  roughness=0.65)
    mat_strip   = buat_material("Mat_Strip_Abu",     (0.18, 0.19, 0.21, 1.0), metallic=0.1,  roughness=0.40)
    mat_logam   = buat_material("Mat_Pin_Logam",     (0.78, 0.80, 0.82, 1.0), metallic=0.9,  roughness=0.22)
    mat_led     = buat_material("Mat_LED_Hijau",     (0.25, 0.95, 0.45, 1.0), roughness=0.2, emission=3.5)

    # 2. Kepala colokan 2-pin di tinggi stopkontak (Z = 0.24 m, menghadap dinding +Y)
    semua_objek.append(buat_silinder("Pin_Kiri",       0.0025, 0.022, (-0.0095,  0.010, 0.240), mat_logam, root, rotasi=(90, 0, 0)))
    semua_objek.append(buat_silinder("Pin_Kanan",      0.0025, 0.022, ( 0.0095,  0.010, 0.240), mat_logam, root, rotasi=(90, 0, 0)))
    semua_objek.append(buat_silinder("Kepala_Colokan", 0.020,  0.036, ( 0.000,  -0.018, 0.240), mat_hitam, root, rotasi=(90, 0, 0), bevel=0.004))
    semua_objek.append(buat_silinder("Leher_Colokan",  0.007,  0.020, ( 0.000,  -0.043, 0.236), mat_karet, root, rotasi=(75, 0, 0)))

    # 3. Kotak adaptor laptop (menapak rata di lantai Z = 0)
    semua_objek.append(buat_kotak("Adaptor_Utama",    (0.110, 0.056, 0.032), (0.080, -0.220, 0.016), mat_hitam, root, bevel=0.007))
    semua_objek.append(buat_kotak("Strip_Adaptor",    (0.112, 0.014, 0.033), (0.080, -0.220, 0.016), mat_strip, root, bevel=0.004))
    semua_objek.append(buat_silinder("Lampu_LED",     0.0038, 0.004,         (0.115, -0.205, 0.032), mat_led,   root))
    semua_objek.append(buat_silinder("Pelindung_In",  0.0065, 0.018,         (0.018, -0.220, 0.016), mat_karet, root, rotasi=(0, 90, 0)))
    semua_objek.append(buat_silinder("Pelindung_Out", 0.0055, 0.018,         (0.142, -0.220, 0.016), mat_karet, root, rotasi=(0, 90, 0)))

    # 4. Kabel 1: melengkung halus dari kepala colokan turun ke kotak adaptor
    titik_kabel_listrik = [
        ( 0.000, -0.048, 0.234),  # Keluar dari leher colokan
        ( 0.000, -0.100, 0.200),  # Melengkung lembut ke depan
        (-0.025, -0.160, 0.060),  # Turun mendekati lantai
        (-0.025, -0.215, 0.016),  # Menapak lantai dan belok ke adaptor
        ( 0.016, -0.220, 0.016),  # Masuk ke pelindung kabel adaptor
    ]
    semua_objek.append(buat_kabel("Kabel_Listrik", titik_kabel_listrik, 0.0042, mat_karet, root))

    # 5. Kabel 2: dari adaptor menuju ujung konektor laptop
    titik_kabel_laptop = [
        (0.144, -0.220, 0.016),   # Keluar dari sisi kanan adaptor
        (0.205, -0.220, 0.012),   # Menjulur ke kanan
        (0.235, -0.255, 0.010),   # Melengkung ke depan (-Y)
        (0.235, -0.320, 0.010),   # Lurus menuju konektor laptop
    ]
    semua_objek.append(buat_kabel("Kabel_Laptop", titik_kabel_laptop, 0.0032, mat_karet, root))

    # 6. Ujung konektor laptop (USB-C)
    semua_objek.append(buat_kotak("Ujung_Konektor", (0.013, 0.026, 0.009), (0.235, -0.332, 0.010), mat_hitam, root, bevel=0.002))
    semua_objek.append(buat_kotak("Tip_Logam_USB",  (0.009, 0.012, 0.005), (0.235, -0.349, 0.010), mat_logam, root, bevel=0.001))

    # 7. Pilih semua bagian & aktifkan tampilan warna
    bpy.ops.object.select_all(action="DESELECT")
    for obj in semua_objek:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root

    aktifkan_tampilan_warna()

    # 8. Export otomatis ke format .glb untuk Godot
    if AUTO_EXPORT_GLB:
        export_path = tentukan_path_export("charger.glb")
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
    bangun_charger()