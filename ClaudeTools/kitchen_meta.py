import json, re, os, glob
SRCM = "/mnt/user-data/uploads/BBangIn2nd - 복사본/Assets/2D Restaurant Bundle/Sprite/Scene/"
WORK = "/home/claude/work/Assets/"
tmpl = open(SRCM + "cooker.png.meta").read()
# strip store origin block
tmpl = re.sub(r"AssetOrigin:\n(  .*\n)+", "", tmpl)
def meta_for(guid, pivot, ppu):
    s = tmpl.replace("guid: 314cb7ba8fd770946b0261915d580f00", "guid: " + guid)
    s = s.replace("    enableMipMap: 0", "    enableMipMap: 1")
    s = s.replace("    filterMode: 0", "    filterMode: 1")
    s = s.replace("  alignment: 0", "  alignment: 9")
    s = s.replace("  spritePivot: {x: 0.5, y: 0.5}", "  spritePivot: {x: %.5f, y: %.5f}" % pivot)
    s = s.replace("  spritePixelsToUnits: 640", "  spritePixelsToUnits: %g" % ppu)
    assert "enableMipMap: 1" in s and "filterMode: 1" in s and "alignment: 9" in s
    return s
art = json.load(open("/home/claude/tools/kitchen_art.json"))
for name, m in art.items():
    open(WORK + "Bbang/Art/Kitchen/%s.png.meta" % name, "w").write(meta_for(m["guid"], tuple(m["pivot"]), m["ppu"]))
# folder metas
import hashlib
def fguid(p): return hashlib.md5(("bbang-folder/" + p).encode()).hexdigest()
for folder in ["Bbang/Art", "Bbang/Art/Kitchen"]:
    open(WORK + folder + ".meta", "w").write("fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n" % fguid(folder))
# bundle metas: smoother downscaling
os.makedirs(WORK + "2D Restaurant Bundle/Sprite/Scene", exist_ok=True)
for m in glob.glob(SRCM + "*.png.meta"):
    s = open(m).read()
    s = s.replace("    enableMipMap: 0", "    enableMipMap: 1").replace("    filterMode: 0", "    filterMode: 1")
    open(WORK + "2D Restaurant Bundle/Sprite/Scene/" + os.path.basename(m), "w").write(s)
print(len(art), "art metas;", len(glob.glob(SRCM + "*.png.meta")), "bundle metas")
