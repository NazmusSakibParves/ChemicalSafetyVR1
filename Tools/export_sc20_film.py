# Exports the animator's Scene 20A.blend (the 2026-11-30 delivery, 780 frames, 24 fps) to Assets/Art/Presentable/3D/Sc20/Sc20Film.glb
# Run:  blender-launcher.exe -b "<...>/3D/Scene 20/Scene 20A.blend" --python Tools/export_sc20_film.py -- "<...>/3D/Scene 20/textures" "<out.glb>" "<log.txt>"
import bpy, os, sys

argv = sys.argv[sys.argv.index("--") + 1:]
tex_dir, out_glb, log_path = argv[0], argv[1], argv[2]
log = open(log_path, "w", encoding="utf-8")


def w(*a):
    log.write(" ".join(str(x) for x in a) + "\n")
    log.flush()


# 1. re-link every picture from the textures folder, cap at 1024 px in memory
by_name = {}
for f in os.listdir(tex_dir):
    by_name[f.lower()] = os.path.join(tex_dir, f)
missing = []
for img in bpy.data.images:
    if img.type != "IMAGE" or img.name in ("Render Result", "Viewer Node"):
        continue
    base = os.path.basename(img.filepath.replace("\\", "/")) if img.filepath else img.name
    p = by_name.get(base.lower()) or by_name.get(img.name.lower())
    if p is None:  # base name with a different extension ('Image_6.001.png' asked, only '.jpg' there): same stem including the suffix
        stem_b = os.path.splitext(base.lower())[0]
        for k, v in by_name.items():
            if os.path.splitext(k)[0] == stem_b:
                p = v
                break
    if p is None:  # names like 'Image_3.002' have no extension: compare with the file name minus its extension
        for k, v in by_name.items():
            if k.rsplit(".", 1)[0] == img.name.lower():
                p = v
                break
    if p is None:  # Blender cuts long names at 63 characters: match by prefix
        stem = os.path.splitext(img.name.lower())[0]
        for k, v in by_name.items():
            if len(stem) >= 20 and os.path.splitext(k)[0].startswith(stem):
                p = v
                break
    if p is None:
        missing.append(img.name)
        continue
    try:
        img.filepath = p
        img.reload()
        if max(img.size) > 1024:
            k = 1024.0 / max(img.size)
            img.scale(max(1, int(img.size[0] * k)), max(1, int(img.size[1] * k)))
    except Exception as e:
        w("img fail", img.name, e)
w("images", len(bpy.data.images), "missing", missing)
# 1a. the man in the grey coat (rig.003: Object_3.002, Object_4) was linked by the animator to pictures that are NOT his skin / clothes
# ('Image_0.002' is a blue atlas, 'Image_0.003' cardboard): he looked grey and metallic. His meshes are the same as the first man's
# (Object_3.001 uses Image_0 / Image_1 / Image_2), so his materials get those pictures.
for mname in ("Material__172.001", "Material__172.002"):
    mat = bpy.data.materials.get(mname)
    if mat is None or not mat.use_nodes:
        continue
    for nd in mat.node_tree.nodes:
        if nd.type == "TEX_IMAGE" and nd.image is not None:
            good = bpy.data.images.get(nd.image.name.split(".")[0])
            if good is not None and good is not nd.image:
                w("relink", mname, nd.image.name, "->", good.name)
                nd.image = good

# 1b. client 2026-11-30: the grey lab coat / apron (mesh6) must reach below the knee.
# Done on the mesh itself (skin weights stay, so it still follows the legs), no new texture, no runtime cost.
# Everything below RAMP_TOP (fraction of the coat height above the hem) is stretched downwards by APRON_EXTRA
# (fraction of the coat height), the part above (pockets, chest, sleeves) keeps its shape.
APRON_EXTRA = 0.40
RAMP_TOP = 0.32
try:
    import mathutils
    coat = bpy.data.objects.get("mesh6")
    if coat is not None:
        me = coat.data
        mw = coat.matrix_world.to_3x3()
        # the local axis that points up in the world
        axis = max(range(3), key=lambda i: abs((mw @ mathutils.Vector([1 if k == i else 0 for k in range(3)])).z))
        sign = 1.0 if (mw @ mathutils.Vector([1 if k == axis else 0 for k in range(3)])).z > 0 else -1.0
        zs = [sign * v.co[axis] for v in me.vertices]
        lo, hi = min(zs), max(zs)
        H = hi - lo
        top = lo + RAMP_TOP * H
        extra = APRON_EXTRA * H
        moved = 0
        # sleeves hang down in the bind pose: their cuffs are below the waist too, but only the SKIRT of the coat is lengthened (a stretched sleeve
        # showed as a thin, long forearm). A vertex belongs to the sleeve when its strongest skin weight is an arm / hand / finger / shoulder bone.
        arm_words = ("arm", "hand", "thumb", "index", "middle", "ring", "pinky", "finger", "shoulder", "clav")
        gname = {g.index: g.name.lower() for g in coat.vertex_groups}

        def is_sleeve(v):
            if not v.groups:
                return False
            top_g = max(v.groups, key=lambda g: g.weight)
            return any(wd in gname.get(top_g.group, "") for wd in arm_words)

        for v in me.vertices:
            z = sign * v.co[axis]
            if z < top and not is_sleeve(v):
                t = (top - z) / (top - lo)          # 0 at the ramp top, 1 at the old hem
                z_new = z - extra * t               # hem goes down by 'extra', the ramp is stretched evenly
                v.co[axis] = sign * z_new
                moved += 1
        me.update()
        w("apron axis", axis, "sign", sign, "H", round(H, 3), "extra", round(extra, 3), "moved", moved)
except Exception as e:
    w("apron fail", e)

# 1d. Blender skins these meshes with "Preserve Volume" (dual quaternion); glTF / Unity can only do plain linear skinning, which pinches the
# elbow, shoulder and wrist: the skin of the arm then shows through the grey coat (orange / black patches at the elbow and the cuff). Cheap, exact fix
# in the mesh itself (no runtime cost): the SKIN of the arms is pushed a little inwards and the coat's sleeves a little outwards along their normals,
# so the coat always stays outside the arm. Hands, head, torso skin and the skirt of the coat are not touched.
try:
    def dom_group(obj, v):
        if not v.groups:
            return ""
        g = max(v.groups, key=lambda x: x.weight)
        for vg in obj.vertex_groups:
            if vg.index == g.group:
                return vg.name.lower()
        return ""

    def is_arm(name):
        if any(k in name for k in ("hand", "thumb", "index", "middle", "ring", "pinky", "finger")):
            return False
        return any(k in name for k in ("arm", "shoulder"))

    for oname, delta in (("Object_3.002", -0.06), ("mesh6", 0.02)):
        ob = bpy.data.objects.get(oname)
        if ob is None:
            continue
        me2 = ob.data
        n_moved = 0
        for v in me2.vertices:
            gn = dom_group(ob, v)
            if is_arm(gn):
                d = delta
                if oname == "mesh6" and ("forearm" in gn):
                    d = 0.05   # full forearm (client: it was a thin tube after the elbow), smoothed below
                # the forearm of the coat loses its volume with linear skinning (thin tube): extra fullness there (more at the middle, none at the elbow bulge)
                if oname == "mesh6" and ("forearm" in gn):
                    d = 0.02
                v.co += v.normal * d
                n_moved += 1
        me2.update()
        if oname == "mesh6":
            # smooth the fuller forearm so the offset does not show the folds of the cloth as bumps (neighbour average, 3 rounds, forearm vertices only)
            import bmesh
            bm = bmesh.new()
            bm.from_mesh(me2)
            bm.verts.ensure_lookup_table()
            fore = [bv for bv in bm.verts if "forearm" in dom_group(ob, me2.vertices[bv.index])]
            for _ in range(3):
                newp = {}
                for bv in fore:
                    nb = [e.other_vert(bv) for e in bv.link_edges]
                    if nb:
                        avg = sum((n.co for n in nb), bv.co * 0) / len(nb)
                        newp[bv.index] = bv.co.lerp(avg, 0.5)
                for i, pco in newp.items():
                    bm.verts[i].co = pco
            bm.to_mesh(me2)
            bm.free()
            me2.update()
        w("arm fit", oname, delta, "vertices", n_moved)
except Exception as e:
    w("arm fit fail", e)

# 1e. The dark cuff bands of the coat sleeves are skinned to the forearm twist bone AND the hand / finger bones: while the hand turns, the band is pulled
# long and kinked ("broken wrist"). Blender hides this with dual-quaternion skinning; in glTF the cuff vertices (dark in the coat picture, strongest weight
# on a forearm twist / hand / finger bone) are therefore attached 100 % to the forearm twist bone of their side, so the cuff stays one rigid ring.
try:
    coat = bpy.data.objects.get("mesh6")
    img = next((i for i in bpy.data.images if "LabCoat" in i.name), None)
    if coat is not None and img is not None and img.size[0] > 0:
        W, H = img.size
        px = img.pixels[:]
        uvl = coat.data.uv_layers.active.data
        first_uv = {}
        for pl in coat.data.polygons:
            for li in pl.loop_indices:
                first_uv.setdefault(coat.data.loops[li].vertex_index, uvl[li].uv[:])
        gname2 = {g.index: g.name for g in coat.vertex_groups}
        twist = {"l": coat.vertex_groups.get("forearm_twist.l"), "r": coat.vertex_groups.get("forearm_twist.r")}
        fingerish = ("hand", "thumb", "index", "middle", "ring", "pinky", "c_pinky")
        n_cuff = 0
        for vi, v in enumerate(coat.data.vertices):
            if vi not in first_uv or not v.groups:
                continue
            u, vv = first_uv[vi]
            x = min(W - 1, max(0, int(u * W)))
            y = min(H - 1, max(0, int(vv * H)))
            k = (y * W + x) * 4
            lum = 0.3 * px[k] + 0.59 * px[k + 1] + 0.11 * px[k + 2]
            if lum >= 0.28:
                continue
            top_g = max(v.groups, key=lambda g: g.weight)
            nm = gname2.get(top_g.group, "").lower()
            if not (nm.startswith("forearm_twist") or any(f in nm for f in fingerish)):
                continue
            side = "l" if (nm.endswith(".l") or (not nm.endswith(".r") and v.co[0] > 0)) else "r"
            tg = twist[side]
            if tg is None:
                continue
            for g in [g.group for g in v.groups]:
                coat.vertex_groups[g].remove([vi])
            tg.add([vi], 1.0, "REPLACE")
            v.co += v.normal * 0.03   # fuller cuff: it covers the wrist, no gap between sleeve and hand
            n_cuff += 1
        w("cuff rigid", n_cuff)
except Exception as e:
    w("cuff rigid fail", e)

# 1f. The dark band of the cuffs (and the dark seams) in the coat picture showed as a black ring with a gap at the wrist. In the animator's video the
# cuff is the same grey-blue cloth as the coat: the dark parts of the coat picture are blended into the coat colour (in memory, the picture file itself is
# not changed). Done AFTER the cuff vertices were found by their dark colour (1e).
try:
    import numpy as np
    img2 = next((i for i in bpy.data.images if "LabCoat" in i.name), None)
    if img2 is not None and img2.size[0] > 0:
        arr = np.array(img2.pixels[:], dtype=np.float32).reshape(-1, 4)
        lum = 0.3 * arr[:, 0] + 0.59 * arr[:, 1] + 0.11 * arr[:, 2]
        light = lum > 0.5
        if light.any():
            mean_col = arr[light, :3].mean(axis=0)
            dark = lum < 0.45
            k = np.clip((0.45 - lum[dark]) / 0.2, 0.0, 1.0)[:, None] * 0.9
            arr[dark, :3] = arr[dark, :3] * (1.0 - k) + mean_col * k
            img2.pixels = arr.ravel().tolist()
            img2.update()
            w("coat picture: dark parts blended", int(dark.sum()), "pixels")
except Exception as e:
    w("coat picture fail", e)

# 1g. THE forearm problem. When the coat man turns his palm up to talk, the forearm twist bone follows the HAND roll fully, so the elbow bone and the twist bone
# differ by about 155 degrees in roll: Blender hides this with dual-quaternion skinning, glTF / Unity (linear skinning) squeeze the forearm to a thin kinked
# tube. A last constraint (copy rotation of the elbow bone, 50 %) makes the twist bone sit half way between elbow and hand: elbow 0 %, twist ~50 %, hand 100 %,
# every step is about 80 degrees and the sleeve keeps its volume. Only this skin-bone's pose changes, the hand, the arm and all positions stay the animator's.
try:
    rg3 = bpy.data.objects.get("rig.003")
    if rg3 is not None:
        n_tw = 0
        for side in ("l", "r"):
            pb = rg3.pose.bones.get("forearm_twist." + side)
            if pb is None or rg3.pose.bones.get("forearm_stretch." + side) is None:
                continue
            c = pb.constraints.new("COPY_ROTATION")
            c.target = rg3
            c.subtarget = "forearm_stretch." + side
            c.target_space = "WORLD"
            c.owner_space = "WORLD"
            c.influence = 0.5
            n_tw += 1
        bpy.context.view_layer.update()
        w("forearm twist pulled half way to the elbow bone", n_tw)
except Exception as e:
    w("forearm twist fail", e)

# 1h. The coat has no hand inside: every weight the coat's vertices have on a HAND / FINGER bone is given to the forearm twist bone of that side. A sleeve vertex
# that follows the hand roll next to one that follows the elbow (about 165 degrees apart) is what squeezed the forearm to a wrinkled tube.
try:
    coat2 = bpy.data.objects.get("mesh6")
    if coat2 is not None:
        hand_words = ("hand", "thumb", "index", "middle", "ring", "pinky", "c_pinky")
        gn2 = {g.index: g.name for g in coat2.vertex_groups}
        tw2 = {"l": coat2.vertex_groups.get("forearm_twist.l"), "r": coat2.vertex_groups.get("forearm_twist.r")}
        n_re = 0
        for vi, v in enumerate(coat2.data.vertices):
            moved_w = {"l": 0.0, "r": 0.0}
            drop = []
            for g in v.groups:
                nm = gn2.get(g.group, "").lower()
                if any(k in nm for k in hand_words):
                    side = "l" if nm.endswith(".l") else ("r" if nm.endswith(".r") else ("l" if v.co[0] > 0 else "r"))
                    moved_w[side] += g.weight
                    drop.append(g.group)
            if not drop:
                continue
            for gi in drop:
                coat2.vertex_groups[gi].remove([vi])
            for side in ("l", "r"):
                if moved_w[side] > 0 and tw2[side] is not None:
                    tw2[side].add([vi], moved_w[side], "ADD")
            n_re += 1
        w("coat hand weights moved to forearm twist", n_re)
except Exception as e:
    w("coat hand weights fail", e)

# 1c. the supervisor's clipboard ('Cube') is held by a CHILD_OF constraint to his hand: glTF drops constraints, so the clipboard
# would stay where it stands at the first frame (it floated in the air). Bake its world movement into keys, constraint removed.
try:
    cube = bpy.data.objects.get("Cube")
    if cube is not None and cube.constraints:
        bpy.ops.object.select_all(action="DESELECT")
        bpy.context.view_layer.objects.active = cube
        cube.select_set(True)
        bpy.ops.nla.bake(frame_start=1, frame_end=780, only_selected=True, visual_keying=True,
                         clear_constraints=True, use_current_action=False, bake_types={"OBJECT"})
        w("clipboard baked", cube.animation_data.action.name if cube.animation_data and cube.animation_data.action else None)
except Exception as e:
    w("clipboard bake fail", e)

# 2. export the whole timeline
sc = bpy.context.scene
sc.frame_start, sc.frame_end = 1, 780
bpy.ops.export_scene.gltf(
    filepath=out_glb,
    export_format="GLB",
    export_animations=True,
    export_animation_mode="SCENE",
    export_frame_range=True,
    export_frame_step=1,
    export_def_bones=True,
    export_cameras=True,
    export_lights=False,
    export_apply=False,
    export_image_format="AUTO",
)
w("exported", out_glb, os.path.getsize(out_glb))
log.close()
