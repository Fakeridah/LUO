from geometry import *
def colour(stops,x):
    return np.stack([np.interp(x,[s[0] for s in stops],[int(s[1][k:k+2],16) for s in stops]) for k in (0,2,4)],-1)
def make_texture(mode):
    x,y=np.meshgrid((np.arange(2688)+.5)/2-16,130-(np.arange(600)+.5)/2)
    u=x+y*.36+8*np.sin(0.033*y+.005*x)
    gold=[(-10,'504cad'),(200,'8951d3'),(392,'ca5adb'),(541,'b43dbe'),(680,'7744c9'),(870,'ef89dc'),(1000,'ffc486'),(1120,'ecc097'),(1245,'b66ed4'),(1320,'ffd28a')]
    prism=[(0,'cbd4eb'),(222,'eee3fb'),(345,'ff6209'),(510,'ff7311'),(575,'ff4379'),(603,'d231fe'),(660,'5242fa'),(724,'06d7ff'),(767,'3acffd'),(855,'efcdbc'),(980,'ffd099'),(1090,'e2ae84'),(1170,'ce97c2'),(1240,'aa68b1'),(1320,'ffb14d')]
    rgb=colour(prism if mode else gold,u)
    sheen=colour([(-152,'42e9ff'),(-141,'9e58ff'),(-119,'ff8add'),(-86,'ffbc84'),(-60,'90ccff'),(18,'fefeff'),(110,'ffde82')],y)
    rgb=rgb*.93+sheen*.07
    alpha=np.ones_like(x)
    if mode:
        # Procedural masks in the model's planar UVs, no reference pixels baked into the mesh.
        a=(x+.56*y+1.85*np.sin(.13*y+.047*x))/13
        b=(y+1.74*np.sin(.089*x-.041*y)+1.2*np.sin(.097*y+.038*x))/11.3
        dist=lambda t: abs(t-np.rint(t))
        line=np.minimum.reduce([dist(a),dist(b),dist(a-b)])*12
        pt=np.hypot(dist(a)*14,dist(b)*12)
        wire=np.maximum(np.clip((.54-line)*2,0,1)*np.clip((x-30+.2*y)/86,0,1),np.clip((1.85-pt)*2,0,1))
        fade=np.clip((x-135+y*.35)/240,0,1)
        g=np.minimum(dist((x+y*.19)/9),dist((y-x*.19)/9))*9
        tx=np.floor((x+y*.19)/9);ty=np.floor((y-x*.19)/9)
        dither=np.mod(np.sin(tx*91.16+ty*65.23)*14732.226,1)
        solid=np.clip(((x-.48*y-188)/217-dither)*5+.38,0,1)
        alpha=np.maximum(wire,solid)
        density=np.clip((x-215)/140,0,1)*np.clip((728-x)/224,0,1)
        rgb*=1-.55*density[...,None]*np.clip(1.32-g[...,None],0,1)
        rgb+=(np.clip((1.75-pt)/1.8,0,1)*100*(1-fade))[...,None]
    grain=np.random.default_rng(92).normal(0,1.1,x.shape)
    rgb=np.clip(rgb+grain[...,None],0,255)
    data=np.dstack((rgb,alpha*255)).astype('uint8')
    stream=io.BytesIO()
    Image.fromarray(data).save(stream,format='PNG')
    return stream.getvalue()
settings=[(.74,.24,[1,1,1]),(.78,.29,[1,1,1]),(.88,.17,[1,1,1]),(.76,.31,[.045,.028,.083]),(.88,.19,[.31,.18,.5]),(.91,.18,[1,.88,.71]),(.25,.5,[.013,.008,.023])]
def glb(pipeline,tex):
    raw=bytearray()
    doc={'asset':{'version':'2.0','generator':'LUO / MenuDagger'},'scene':0,'scenes':[{'nodes':[0]}],'nodes':[{'name':'LUO_Dagger','children':list(range(1,len(parts)+1))}],'meshes':[],'materials':[],'accessors':[],'bufferViews':[],'textures':[{'source':0}]}
    def buf(data):
        view={'buffer':0,'byteOffset':len(raw),'byteLength':len(data)}
        raw.extend(data);raw.extend(b'\0'*(-len(raw)%4))
        doc['bufferViews'].append(view)
        return len(doc['bufferViews'])-1
    def acc(array,kind,component=5126):
        a={'bufferView':buf(np.ascontiguousarray(array).tobytes()),'type':kind,'componentType':component,'count':len(array)}
        if kind=='VEC3':
            a.update(min=array.min(0).tolist(),max=array.max(0).tolist())
        doc['accessors'].append(a)
        return len(doc['accessors'])-1
    doc['images']=[{'bufferView':buf(tex),'mimeType':'image/png'}]
    for j,(m,(metal,rough,tint)) in enumerate(zip(MATS,settings)):
        pbr={'baseColorFactor':tint+[1],'metallicFactor':metal,'roughnessFactor':rough}
        mat={'name':m,'pbrMetallicRoughness':pbr}
        if j<=2:
            pbr['baseColorTexture']={'index':0}
            mat.update(emissiveTexture={'index':0},emissiveFactor=[.09]*3)
        if pipeline and j==1:
            mat.update(alphaMode='MASK',alphaCutoff=.38,doubleSided=True,emissiveFactor=[.72]*3)
            pbr.update(metallicFactor=.48)
        doc['materials'].append(mat)
    for name,P,N,uv,F,mid in parts:
        texcoord=uv.copy();texcoord[:,1]=1-texcoord[:,1]
        attrs={'POSITION':acc(P,'VEC3'),'NORMAL':acc(N,'VEC3'),'TEXCOORD_0':acc(texcoord,'VEC2')}
        prim=[{'attributes':attrs,'material':int(i),'indices':acc(F[mid==i].flatten().astype('<u2'),'SCALAR',5123)} for i in np.unique(mid)]
        doc['nodes'].append({'name':name,'mesh':len(doc['meshes'])})
        doc['meshes'].append({'name':name,'primitives':prim})
    doc['buffers']=[{'byteLength':len(raw)}]
    blob=json.dumps(doc,separators=(',',':')).encode()
    blob+=b' '*(-len(blob)%4)
    path=ROOT/('LUO_Pipeline.glb' if pipeline else 'LUO_Iridescent.glb')
    path.write_bytes(struct.pack('<4sIII4s',b'glTF',2,28+len(blob)+len(raw),len(blob),b'JSON')+blob+struct.pack('<I4s',len(raw),b'BIN\0')+raw)
def obj():
    with (OUT/'LUO_Dagger.obj').open('w',newline='\n') as f:
        f.write('mtllib LUO_Dagger.mtl\n')
        base=1
        for name,P,N,uv,F,mid in parts:
            f.write('o '+name+'\ng '+name+'\n')
            np.savetxt(f,P,fmt='v %.9f %.9f %.9f')
            np.savetxt(f,uv,fmt='vt %.8f %.8f')
            np.savetxt(f,N,fmt='vn %.8f %.8f %.8f')
            for idx in np.unique(mid):
                f.write('usemtl '+MATS[idx]+'\n')
                for a,b,c in F[mid==idx]+base:f.write(f'f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}\n')
            base+=len(P)
    with (OUT/'LUO_Dagger.mtl').open('w',newline='\n') as f:
        for j,(m,(_,rough,t)) in enumerate(zip(MATS,settings)):
            f.write(f'newmtl {m}\nKd {t[0]} {t[1]} {t[2]}\nKs 0.75 0.75 0.75\nNs {int(1000*(1-rough))}\nillum 2\n')
            if j<=2:f.write('map_Kd LUO_Iridescent.png\n')
            f.write('\n')
for mode in (False,True):
    tex=make_texture(mode)
    (OUT/('LUO_Pipeline.png' if mode else 'LUO_Iridescent.png')).write_bytes(tex)
    glb(mode,tex)
obj()
