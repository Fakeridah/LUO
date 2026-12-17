from geometry import *
import zipfile
data={'materials':MATS,'meshes':[]}
for name,P,N,uv,F,mid in parts:
    data['meshes'].append(dict(name=name,positions=P.astype(float).round(9).tolist(),normals=N.astype(float).round(8).tolist(),uv0=uv.astype(float).round(8).tolist(),triangles=F.tolist(),materialIndices=mid.tolist()))
obj=(OUT/'LUO_Dagger.obj').read_text().splitlines()
assert sum(l.startswith('v ') for l in obj)==sum(len(p[1]) for p in parts)
assert sum(l.startswith('f ') for l in obj)==sum(len(p[4]) for p in parts)
for l in obj:
    if l.startswith('f '):
        for group in l.split()[1:]:
            a,b,c=map(int,group.split('/'))
            assert a==b==c and 0<a<=sum(len(p[1]) for p in parts)
for name in ['LUO_Iridescent','LUO_Pipeline']:
    blob=(ROOT/(name+'.glb')).read_bytes()
    L=struct.unpack_from('<I',blob,12)[0]
    doc=json.loads(blob[20:20+L])
    view=doc['bufferViews'][doc['images'][0]['bufferView']]
    offset=28+L+view['byteOffset']
    assert blob[offset:offset+view['byteLength']]==(OUT/(name+'.png')).read_bytes()
archive=ROOT/'LUO_Dagger_Pack.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for d in (ROOT,ROOT/'Source',OUT):
        for p in sorted(d.iterdir()):
            if p.suffix in {'.glb','.png','.obj','.mtl','.md','.py'}:z.write(p,p.relative_to(ROOT.parents[1]).as_posix())
    z.writestr('MeshData.json',json.dumps(data,separators=(',',':')))
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    assert len(json.loads(z.read('MeshData.json'))['meshes'])==len(parts)
    print('verified',len(z.namelist()),'files',archive.stat().st_size,'bytes')
