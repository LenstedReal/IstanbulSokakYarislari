#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - minimal GLB 2.0 reader/writer shared by carforge_isy.py and the preview renderer.

Writes exactly what Assets/_Project/Scripts/Game/World/GlbLoader.cs parses: float32 POSITION/NORMAL/TEXCOORD_0,
uint32 indices (componentType 5125), one buffer, tightly packed bufferViews (no byteStride), PNG images,
pbrMetallicRoughness + emissiveFactor + KHR_materials_clearcoat, alphaMode BLEND for glass, node translation only.
"""
import json, os, struct
import numpy as np

CT = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}
NC = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}


class GlbIn:
    """Parsed GLB: json dict + binary chunk; helpers to fetch accessors and walk nodes."""

    def __init__(self, path):
        d = open(path, 'rb').read()
        assert struct.unpack('<I', d[:4])[0] == 0x46546C67, path
        jl = struct.unpack('<I', d[12:16])[0]
        self.J = json.loads(d[20:20 + jl])
        bs = 20 + jl
        bl = struct.unpack('<I', d[bs:bs + 4])[0]
        self.bin = d[bs + 8:bs + 8 + bl]
        self.path = path

    def view_bytes(self, bv_index):
        bv = self.J['bufferViews'][bv_index]
        o = bv.get('byteOffset', 0)
        return self.bin[o:o + bv['byteLength']]

    def image_bytes(self, im):
        """Gomulu gorsel ya da haritalarin ortak dokusu (uri: Resources yolu, uzantisiz)."""
        if 'uri' not in im:
            return self.view_bytes(im['bufferView'])
        root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'unity-game', 'Assets', '_Project', 'Resources')
        return open(os.path.join(root, im['uri'] + '.bytes'), 'rb').read()

    def acc(self, ai):
        a = self.J['accessors'][ai]
        bv = self.J['bufferViews'][a['bufferView']]
        off = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
        nc = NC[a['type']]; dt = np.dtype(CT[a['componentType']])
        st = bv.get('byteStride', 0)
        if st and st != nc * dt.itemsize:
            raw = np.frombuffer(self.bin, np.uint8, a['count'] * st, off).reshape(-1, st)[:, :nc * dt.itemsize]
            out = np.ascontiguousarray(raw).view(dt).reshape(a['count'], nc)
        else:
            out = np.frombuffer(self.bin, dt, a['count'] * nc, off).reshape(a['count'], nc)
        return out if nc > 1 else out[:, 0]

    def node(self, name):
        for i, n in enumerate(self.J['nodes']):
            if n.get('name') == name:
                return i, n
        return None, None

    def nodes_named(self, name):
        return [(i, n) for i, n in enumerate(self.J['nodes']) if n.get('name') == name]

    def mesh_prims(self, mesh_index):
        """[(material_name, P, N, UV|None, I(m,3))] in mesh-local space."""
        out = []
        for p in self.J['meshes'][mesh_index]['primitives']:
            at = p['attributes']
            P = self.acc(at['POSITION']).astype(np.float64)
            N = self.acc(at['NORMAL']).astype(np.float64) if 'NORMAL' in at else None
            UV = self.acc(at['TEXCOORD_0']).astype(np.float64) if 'TEXCOORD_0' in at else None
            I = self.acc(p['indices']).astype(np.int64).reshape(-1, 3) if 'indices' in p else np.arange(len(P)).reshape(-1, 3)
            mname = self.J['materials'][p['material']]['name'] if 'material' in p else 'default'
            out.append((mname, P, N, UV, I))
        return out

    def material(self, name):
        for m in self.J['materials']:
            if m.get('name') == name:
                return m
        return None

    def image_of_material(self, name):
        """PNG bytes of the baseColorTexture of the named material (or None)."""
        m = self.material(name)
        if not m:
            return None
        t = m.get('pbrMetallicRoughness', {}).get('baseColorTexture')
        if not t:
            return None
        src = self.J['textures'][t['index']]['source']
        im = self.J['images'][src]
        return self.image_bytes(im), im.get('mimeType', 'image/png'), im.get('name', name)

    def walk(self):
        """Yield (node_index, node, world 4x4 matrix, depth) for every node (translation/rotation/scale)."""
        nodes = self.J['nodes']
        ch = set(c for n in nodes for c in n.get('children', []))
        res = []

        def mat(n):
            M = np.eye(4)
            x, y, z, w = n.get('rotation', [0, 0, 0, 1])
            R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                          [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                          [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
            M[:3, :3] = R * np.array(n.get('scale', [1, 1, 1]))
            M[:3, 3] = n.get('translation', [0, 0, 0])
            return M

        def rec(i, P, d):
            M = P @ mat(nodes[i]); res.append((i, nodes[i], M, d))
            for c in nodes[i].get('children', []):
                rec(c, M, d + 1)
        roots = [i for i in self.J['scenes'][self.J.get('scene', 0)]['nodes']] if 'scenes' in self.J else \
            [i for i in range(len(nodes)) if i not in ch]
        for r in roots:
            rec(r, np.eye(4), 0)
        return res

    def world_prims(self):
        """[(node_name, material_name, P_world, N_world, UV, I)] for the whole scene."""
        out = []
        for i, n, M, d in self.walk():
            if 'mesh' not in n:
                continue
            for mname, P, N, UV, I in self.mesh_prims(n['mesh']):
                W = P @ M[:3, :3].T + M[:3, 3]
                if N is not None:
                    Nw = N @ np.linalg.inv(M[:3, :3]).T
                    Nw /= np.linalg.norm(Nw, axis=1, keepdims=True) + 1e-12
                else:
                    Nw = None
                out.append((n.get('name'), mname, W, Nw, UV, I))
        return out


class GlbOut:
    """Builds a GLB. Materials are passed as finished glTF dicts (name must be unique); textures as encoded bytes."""

    def __init__(self, generator='LR carforge_isy'):
        self.bin = bytearray(); self.views = []; self.accessors = []; self.images = []; self.textures = []
        self.materials = []; self.meshes = []; self.nodes = []; self.matindex = {}; self.imgindex = {}
        self.generator = generator; self.ext = set()

    def _view(self, data, target=None):
        while len(self.bin) % 4:
            self.bin.append(0)
        off = len(self.bin); self.bin += data
        v = dict(buffer=0, byteOffset=off, byteLength=len(data))
        if target:
            v['target'] = target
        self.views.append(v)
        return len(self.views) - 1

    def _acc(self, arr, ctype, atype, target, minmax=False):
        arr = np.ascontiguousarray(arr)
        a = dict(bufferView=self._view(arr.tobytes(), target), componentType=ctype, count=int(len(arr)), type=atype)
        if minmax:
            a['min'] = [float(x) for x in arr.min(0)]; a['max'] = [float(x) for x in arr.max(0)]
        self.accessors.append(a)
        return len(self.accessors) - 1

    def image(self, key, data, mime='image/png'):
        if key in self.imgindex:
            return self.imgindex[key]
        self.images.append(dict(bufferView=self._view(bytes(data)), mimeType=mime, name=key))
        self.textures.append(dict(source=len(self.images) - 1, sampler=0))
        self.imgindex[key] = len(self.textures) - 1
        return self.imgindex[key]

    def material(self, mdict):
        name = mdict['name']
        if name in self.matindex:
            return self.matindex[name]
        m = json.loads(json.dumps(mdict))
        for e in m.get('extensions', {}):
            self.ext.add(e)
        self.materials.append(m)
        self.matindex[name] = len(self.materials) - 1
        return self.matindex[name]

    def mesh(self, name, prims):
        """prims: [(material_name, P, N, UV|None, I(m,3))] already in glTF space and winding (CCW outward)."""
        out = []
        for mname, P, N, UV, I in prims:
            if len(I) == 0:
                continue
            P = np.asarray(P, np.float32); N = np.asarray(N, np.float32)
            n = np.linalg.norm(N, axis=1, keepdims=True); N = N / np.where(n < 1e-12, 1, n)
            at = dict(POSITION=self._acc(P, 5126, 'VEC3', 34962, True), NORMAL=self._acc(N, 5126, 'VEC3', 34962))
            if UV is not None:
                at['TEXCOORD_0'] = self._acc(np.asarray(UV, np.float32), 5126, 'VEC2', 34962)
            idx = self._acc(np.asarray(I, np.uint32).reshape(-1), 5125, 'SCALAR', 34963)
            out.append(dict(attributes=at, indices=idx, material=self.matindex[mname], mode=4))
        self.meshes.append(dict(name=name, primitives=out))
        return len(self.meshes) - 1

    def node(self, name, mesh=None, t=None, children=None):
        n = dict(name=name)
        if mesh is not None:
            n['mesh'] = mesh
        if t is not None:
            n['translation'] = [float(x) for x in t]
        if children:
            n['children'] = list(children)
        self.nodes.append(n)
        return len(self.nodes) - 1

    def write(self, path, root):
        while len(self.bin) % 4:
            self.bin.append(0)
        j = dict(asset=dict(version='2.0', generator=self.generator), scene=0, scenes=[dict(nodes=[root])],
                 nodes=self.nodes, meshes=self.meshes, accessors=self.accessors, bufferViews=self.views,
                 materials=self.materials, buffers=[dict(byteLength=len(self.bin))])
        if self.images:
            j['images'] = self.images; j['textures'] = self.textures
            j['samplers'] = [dict(wrapS=10497, wrapT=10497, minFilter=9987, magFilter=9729)]
        if self.ext:
            j['extensionsUsed'] = sorted(self.ext)
        js = json.dumps(j, separators=(',', ':')).encode()
        while len(js) % 4:
            js += b' '
        out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(self.bin))
        out += struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(self.bin), 0x004E4942) + bytes(self.bin)
        open(path, 'wb').write(out)
        return len(out)
