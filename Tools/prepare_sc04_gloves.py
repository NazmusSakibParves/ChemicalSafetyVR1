"""Shrinks the artist's Scenario 4 glove model for the Quest (low VR RAM, same file size class as before).

Source: Downloads/Scene 04/gloves1.glb (read only, never modified).
Output: Assets/Art/Presentable/3D/Sc04/gloves1.glb (same name and GUID: Scenario 4 and Scenario 8 both load it by path).

Geometry, node names and UVs are kept untouched. Only the embedded textures change:
  * knit base colour + knit normal -> 512 px JPEG (the weave detail is in the normal map; the base colour is near black)
  * knit roughness                 -> 128 px JPEG (almost flat)
  * black plastic (3 maps)         -> 64 px JPEG (they are flat colours: 2048 px ones were 2 KB of information)
The glTF importer keeps textures uncompressed (RGB24 with mipmaps), so every pixel counts for the headset RAM: about 21 MB at 1024 / 512,
about 5 MB with this budget, with the same look.
The knit opacity map only ever goes from 0.53 to 1.0 (it never makes holes), so the knit material is switched from alpha BLEND to OPAQUE and
the alpha channel is dropped: no sorting artefacts, no transparent overdraw on the headset, a much smaller file.

    python Tools/prepare_sc04_gloves.py [path-to-gloves1.glb]
"""
import io
import json
import os
import struct
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEFAULT_SRC = os.path.join(os.path.expanduser("~"), "Downloads", "Scene 04", "gloves1.glb")
OUT = os.environ.get("GLOVE_OUT", os.path.join(ROOT, "Assets", "Art", "Presentable", "3D", "Sc04", "gloves1.glb"))
EDGE_BY_NAME = (("Knit_Normal", 512), ("Knit_Basecolor", 512), ("Knit_Roughness", 128), ("BlackPlastic", 64))
DEFAULT_EDGE = 128
JPEG_Q = 80


def read_glb(path):
    data = open(path, "rb").read()
    off = 12
    js = blob = None
    while off + 8 <= len(data):
        length, ctype = struct.unpack_from("<II", data, off)
        chunk = data[off + 8:off + 8 + length]
        if ctype == 0x4E4F534A:
            js = json.loads(chunk)
        elif ctype == 0x004E4942:
            blob = chunk
        off += 8 + length
    return js, blob


def write_glb(path, js, views):
    out = bytearray()
    for i, view in enumerate(views):
        while len(out) % 4:
            out.append(0)
        js["bufferViews"][i]["byteOffset"] = len(out)
        js["bufferViews"][i]["byteLength"] = len(view)
        out.extend(view)
    js["buffers"][0]["byteLength"] = len(out)
    payload = json.dumps(js, separators=(",", ":")).encode("utf-8")
    while len(payload) % 4:
        payload += b" "
    total = 12 + 8 + len(payload) + 8 + len(out)
    with open(path, "wb") as f:
        f.write(struct.pack("<4sII", b"glTF", 2, total))
        f.write(struct.pack("<I4s", len(payload), b"JSON"))
        f.write(payload)
        f.write(struct.pack("<I4s", len(out), b"BIN\x00"))
        f.write(out)


def whiten(im):
    """The artist's knit colour map is a neutral grey (luminance 58..122 of 255, median 100) because the material is called 'Knitted Fabric
    Black'. The glove is the WHITE cotton glove of the question, so the same weave pattern is lifted to white (median about 218) and its contrast
    is DOUBLED (x1.9): the stitches read as grey grooves on white, so the learner sees at once that it is a knitted cotton glove, not a plain
    white one. A very slight warm tint keeps it reading as cotton."""
    tint = (1.0, 0.985, 0.955)
    bands = []
    for c, k in zip(im.split(), tint):
        bands.append(c.point(lambda v, k=k: max(0, min(255, int((218 + (v - 100) * 1.9) * k)))))
    return Image.merge("RGB", bands)


def shrink(blob, name):
    im = Image.open(io.BytesIO(blob))
    edge = DEFAULT_EDGE
    for key, size in EDGE_BY_NAME:
        if key in name:
            edge = size
            break
    if max(im.size) > edge:
        im = im.copy()
        im.thumbnail((edge, edge), Image.Resampling.LANCZOS)
    buf = io.BytesIO()
    im = im.convert("RGB")
    if "Knit_Basecolor" in name:
        im = whiten(im)
    im.save(buf, "JPEG", quality=JPEG_Q, optimize=True)
    return buf.getvalue(), "image/jpeg", im.size


def main():
    src = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_SRC
    js, blob = read_glb(src)
    views = []
    for bv in js["bufferViews"]:
        start = bv.get("byteOffset", 0)
        views.append(bytearray(blob[start:start + bv["byteLength"]]))
    for im in js.get("images", []):
        vi = im.get("bufferView")
        if vi is None:
            continue
        before = len(views[vi])
        new, mime, size = shrink(bytes(views[vi]), im.get("name", ""))
        views[vi] = bytearray(new)
        im["mimeType"] = mime
        print("  image", im.get("name"), size, before, "->", len(new))
    for mat in js.get("materials", []):
        if mat.get("alphaMode") == "BLEND":
            del mat["alphaMode"]  # glTF default = OPAQUE
            print("  material", mat.get("name"), "BLEND -> OPAQUE")
            if "normalTexture" in mat:
                mat["normalTexture"]["scale"] = 2.0  # stronger weave relief under the light
                print("  material", mat.get("name"), "normal scale 2.0")
    write_glb(OUT, js, views)
    print("gloves1.glb", os.path.getsize(src), "->", os.path.getsize(OUT))


if __name__ == "__main__":
    main()
