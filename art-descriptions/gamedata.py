"""Offline access to the 9 Kings asset files: objects, typed models (MonoBehaviour fields, read with a
type tree generated from the game's managed DLLs) and pointer resolution."""
import os
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
from UnityPy.helpers import TypeTreeHelper as H

GAME = os.environ.get("NINEKINGS_DATA", os.path.expanduser(
    "~/Library/Application Support/Steam/steamapps/common/9 Kings/9Kings.app/Contents/Resources/Data"))
UNITY = "6000.3.8f1"


class GameData:
    def __init__(self):
        self.env = UnityPy.load(GAME + "/data.unity3d")
        self.env.path = GAME
        self.files = {}
        for o in self.env.objects:
            self.files.setdefault(o.assets_file.name.lower(), o.assets_file)
        self.script = {}  # (file, path_id) -> class name
        cache = {}
        for o in self.env.objects:
            if o.type.name != "MonoBehaviour":
                continue
            try:
                p = o.read(check_read=False).m_Script
                k = (o.assets_file.name, p.m_FileID, p.m_PathID)
                if k not in cache:
                    cache[k] = p.read().m_ClassName
                self.script[self.key(o)] = cache[k]
            except Exception:
                pass
        g = TypeTreeGenerator(UNITY)
        managed = GAME + "/Managed"
        for f in sorted(os.listdir(managed)):
            if f.endswith(".dll"):
                with open(f"{managed}/{f}", "rb") as fh:
                    try:
                        g.load_dll(fh.read())
                    except Exception:
                        pass
        self.env.typetree_generator = g
        for f in self.files.values():
            f.environment.typetree_generator = g

    @staticmethod
    def key(o):
        return (o.assets_file.name, o.path_id)

    def deref(self, af, p):
        """Resolve a raw {m_FileID, m_PathID} dict found in an object of file `af`."""
        if not p or not p.get("m_PathID"):
            return None
        f = af
        if p["m_FileID"]:
            name = os.path.basename(af.externals[p["m_FileID"] - 1].path).lower()
            f = self.files.get(name)
            if f is None:
                return None
        return f.objects.get(p["m_PathID"])

    def models(self, cls):
        for o in self.env.objects:
            if o.type.name == "MonoBehaviour" and self.script.get(self.key(o)) == cls:
                yield o

    def fields(self, o):
        """A MonoBehaviour's serialized fields as a dict, read field by field up to the first that
        cannot be parsed (everything before it is good)."""
        node = o.generate_monobehaviour_node()
        r = o.reader
        o.reset()
        cfg = H.TypeTreeConfig(as_dict=True, assetsfile=o.assets_file, has_registry=False)
        out = {}
        for c in node.m_Children:
            try:
                out[c.m_Name] = H.read_value(c, r, cfg)
            except Exception:
                break
        return out

    def sprite(self, o, field):
        """The image of a Sprite field of model `o`, or None."""
        f = self.fields(o)
        s = self.deref(o.assets_file, f.get(field))
        return s.read().image.convert("RGBA") if s else None
