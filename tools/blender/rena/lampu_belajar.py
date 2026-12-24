import os
import math
import bpy

# A-09 : Lampu Meja — (Ruang Belajar)
# Pembuat : Rena Fiantina (251511028)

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


def buat_material(nama, warna, metallic=0.0, roughness=0.55, emission=0.0):
    """
    Membuat material permukaan objek.
    - emission > 0 membuat objek tampak menyala/bercahaya (untuk bohlam & dalam kap).
    """
    mat = bpy.data.materials.new(name=nama)
    mat.use_nodes = True
    mat.diffuse_color = warna

    bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf:
        bsdf.inputs["Base Color"].default_value = warna
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness

        # Aktifkan cahaya emission jika nilainya > 0 (kompatibel Blender 4 & 5)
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


def buat_silinder(nama, radius, tinggi, lokasi, mat, parent, rotasi=(0.0, 0.0, 0.0), bevel=0.0):
    """Membuat silinder halus (untuk alas, tombol, sendi, dan leher kap)."""
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=32,
        radius=radius,
        depth=tinggi,
        location=lokasi,
        rotation=(math.radians(rotasi[0]), math.radians(rotasi[1]), math.radians(rotasi[2]))
    )
    obj = bpy.context.active_object
    obj.name = nama

    # Haluskan sisi lengkung silinder, biarkan tutup atas & bawah rata
    for poly in obj.data.polygons:
        poly.use_smooth = abs(poly.normal.z) < 0.5

    if bevel > 0.0:
        mod = obj.modifiers.new(name="Bevel", type="BEVEL")
        mod.width = bevel
        mod.segments = 2

    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def buat_lengan(nama, titik_awal, titik_akhir, tebal, mat, parent):
    """
    Membuat batang kayu yang otomatis menyambungkan dua titik sendi (x, z).
    Tujuannya agar lengan lampu selalu menempel pas ke sendi tanpa celah.
    """
    x1, z1 = titik_awal
    x2, z2 = titik_akhir
    dx = x2 - x1
    dz = z2 - z1

    panjang = math.hypot(dx, dz)
    pusat = ((x1 + x2) / 2.0, 0.0, (z1 + z2) / 2.0)
    sudut_y = math.atan2(dx, dz)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=pusat)
    obj = bpy.context.active_object
    obj.name = nama
    obj.scale = (tebal, tebal, panjang)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.rotation_euler = (0.0, sudut_y, 0.0)

    mod = obj.modifiers.new(name="Bevel", type="BEVEL")
    mod.width = 0.003
    mod.segments = 2

    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def buat_kubah_kap(nama, radius, batas_potong_z, tebal, mat, parent):
    """
    Membuat kap lampu berbentuk kubah bundar terbuka di bawah:
    bola UV -> potong bagian bawah pakai Bisect -> beri ketebalan pakai Solidify.
    """
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, radius=radius, location=(0.0, 0.0, 0.0))
    obj = bpy.context.active_object
    obj.name = nama

    # Masuk Edit Mode untuk memotong bagian bawah bola agar terbuka
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.bisect(
        plane_co=(0.0, 0.0, batas_potong_z),
        plane_no=(0.0, 0.0, 1.0),
        clear_inner=True
    )
    bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.object.shade_smooth()

    # Tambah ketebalan dinding kap (jika tebal > 0)
    if tebal > 0.0:
        solid = obj.modifiers.new(name="Solidify", type="SOLIDIFY")
        solid.thickness = tebal
        solid.offset = 1.0

    pasang_material(obj, mat)
    obj.parent = parent
    return obj


def aktifkan_tampilan_warna():
    """Mengubah 3D Viewport ke Material Preview supaya warna & nyala lampu langsung terlihat."""
    for window in bpy.context.window_manager.windows:
        for area in window.screen.areas:
            if area.type == "VIEW_3D":
                for space in area.spaces:
                    if space.type == "VIEW_3D":
                        space.shading.type = "MATERIAL"


def bangun_lampu_meja():
    """Menyusun seluruh bagian Lampu Meja Cozy Semi-Stylized."""
    bersihkan_scene()

    # Induk utama di (0, 0, 0) supaya seluruh lampu jadi 1 kesatuan di Godot
    root = bpy.data.objects.new("Lampu_Meja_Root", None)
    bpy.context.scene.collection.objects.link(root)
    semua_objek = [root]

    # 1. PALET WARNA SESUAI REFERENSI (Abu hangat + Kayu terang + Kuning hangat)
    mat_abu = buat_material("Mat_Abu_Lampu", (0.32, 0.35, 0.39, 1.0), metallic=0.15, roughness=0.45)
    mat_abu_gelap = buat_material("Mat_Abu_Pin", (0.20, 0.22, 0.25, 1.0), metallic=0.25, roughness=0.45)
    mat_kayu = buat_material("Mat_Kayu_Lengan", (0.76, 0.56, 0.34, 1.0), metallic=0.0, roughness=0.55)
    mat_dalam_kap = buat_material("Mat_Dalam_Kap", (1.00, 0.80, 0.38, 1.0), roughness=0.40, emission=1.5)
    mat_bohlam = buat_material("Mat_Bohlam_Nyala", (1.00, 0.92, 0.68, 1.0), roughness=0.20, emission=4.0)

    # 2. ALAS BUNDAR & TOMBOL SAKLAR
    semua_objek.append(buat_silinder("Alas_Lampu", 0.095, 0.032, (0.000, 0.0, 0.016), mat_abu, root, bevel=0.005))
    semua_objek.append(buat_silinder("Tombol_Saklar", 0.014, 0.014, (0.048, 0.0, 0.036), mat_abu_gelap, root, bevel=0.002))

    # 3. TITIK SENDI & DUA LENGAN KAYU BERBENTUK SIKU
    p0 = (-0.042, 0.056)
    p1 = (-0.115, 0.225)
    p2 = (-0.011, 0.363)

    # Dudukan kotak engsel bawah yang menyambung alas ke sendi p0
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(p0[0], 0.0, 0.044))
    dudukan = bpy.context.active_object
    dudukan.name = "Dudukan_Engsel_Bawah"
    dudukan.scale = (0.034, 0.032, 0.032)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    pasang_material(dudukan, mat_abu)
    dudukan.parent = root
    semua_objek.append(dudukan)

    # Sendi bawah (silinder abu + pin kayu)
    semua_objek.append(buat_silinder("Sendi_Bawah", 0.017, 0.034, (p0[0], 0.0, p0[1]), mat_abu, root, rotasi=(90, 0, 0), bevel=0.002))
    semua_objek.append(buat_silinder("Pin_Sendi_Bawah", 0.007, 0.038, (p0[0], 0.0, p0[1]), mat_kayu, root, rotasi=(90, 0, 0)))

    # Lengan kayu bawah (p0 -> p1) & lengan kayu atas (p1 -> p2)
    semua_objek.append(buat_lengan("Lengan_Bawah", p0, p1, 0.024, mat_kayu, root))
    semua_objek.append(buat_lengan("Lengan_Atas", p1, p2, 0.024, mat_kayu, root))

    # Sendi siku tengah (silinder abu + pin kayu)
    semua_objek.append(buat_silinder("Sendi_Siku", 0.024, 0.036, (p1[0], 0.0, p1[1]), mat_abu, root, rotasi=(90, 0, 0), bevel=0.003))
    semua_objek.append(buat_silinder("Pin_Sendi_Siku", 0.010, 0.040, (p1[0], 0.0, p1[1]), mat_kayu, root, rotasi=(90, 0, 0)))

    # Sendi atas (silinder kayu + pin abu gelap, sesuai referensi)
    semua_objek.append(buat_silinder("Sendi_Atas", 0.021, 0.034, (p2[0], 0.0, p2[1]), mat_kayu, root, rotasi=(90, 0, 0), bevel=0.003))
    semua_objek.append(buat_silinder("Pin_Sendi_Atas", 0.009, 0.038, (p2[0], 0.0, p2[1]), mat_abu_gelap, root, rotasi=(90, 0, 0)))

    # 4. KEPALA LAMPU
    # Semua bagian kepala dijadikan anak dari 1 pivot agar miring serempak -32°
    pivot_kepala = bpy.data.objects.new("Kepala_Lampu_Pivot", None)
    bpy.context.scene.collection.objects.link(pivot_kepala)
    pivot_kepala.parent = root
    pivot_kepala.location = (0.072, 0.0, 0.315)
    pivot_kepala.rotation_euler = (0.0, math.radians(-32.0), 0.0)
    semua_objek.append(pivot_kepala)

    # Leher silinder belakang kap lampu
    kap_atas = buat_silinder("Kap_Atas", 0.044, 0.068, (0.0, 0.0, 0.106), mat_abu, pivot_kepala, bevel=0.008)
    semua_objek.append(kap_atas)

    # Kubah kap luar & lapisan dalam kap
    kap_luar = buat_kubah_kap("Kap_Kubah_Luar", 0.094, -0.022, 0.008, mat_abu, pivot_kepala)
    kap_dalam = buat_kubah_kap("Kap_Kubah_Dalam", 0.091, -0.020, 0.000, mat_dalam_kap, pivot_kepala)
    semua_objek.append(kap_luar)
    semua_objek.append(kap_dalam)

    # Bohlam bundar menyala kuning hangat di dalam kap
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=0.036, location=(0.0, 0.0, 0.004))
    bohlam = bpy.context.active_object
    bohlam.name = "Bohlam_Lampu"
    bpy.ops.object.shade_smooth()
    pasang_material(bohlam, mat_bohlam)
    bohlam.parent = pivot_kepala
    semua_objek.append(bohlam)

    # 5. PILIH SEMUA OBJEK & AKTIFKAN TAMPILAN WARNA
    bpy.ops.object.select_all(action="DESELECT")
    for obj in semua_objek:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = root

    aktifkan_tampilan_warna()

    # 6. EXPORT OTOMATIS KE FORMAT .GLB UNTUK GODOT
    if AUTO_EXPORT_GLB:
        export_path = tentukan_path_export("lampu_meja.glb")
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
    bangun_lampu_meja()
