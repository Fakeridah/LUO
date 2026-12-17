"""Offline mesh preview. Loads packed glTF, depth-tests triangles and shades with a procedural studio."""
import io,json,struct
from pathlib import Path
import numpy as np
from PIL import Image
R=Path(__file__).resolve().parents[1]
def unit(a):return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-9)
def render(name,pitch=-24,roll=-26,scale=1.05,width=1440,height=840,S=2,suffix=''):
    data=(R/(name+'.glb')).read_bytes()
    magic,version,sz,js,_=struct.unpack('<4sIII4s',data[:20])
    assert magic==b'glTF' and version==2 and sz==len(data)
    doc=json.loads(data[20:20+js])
    buf=memoryview(data)[28+js:]
    assert len(buf)==doc['buffers'][0]['byteLength']
    def view(n):
        v=doc['bufferViews'][n]
        return buf[v['byteOffset']:v['byteOffset']+v['byteLength']]
    def read(n):
        a=doc['accessors'][n]
        return np.frombuffer(view(a['bufferView']),dtype={5126:'<f4',5123:'<u2'}[a['componentType']]).reshape(a['count'],-1)
    texture=np.asarray(Image.open(io.BytesIO(view(doc['images'][0]['bufferView']))))
    w,h=width*S,height*S
    x,z=np.radians([pitch,roll]);c,s=np.cos,np.sin
    mat=np.array([[c(z),-s(z),0],[s(z),c(z),0],[0,0,1]])@np.array([[1,0,0],[0,c(x),-s(x)],[0,s(x),c(x)]])
    v=[];f=[];m=[];offset=0
    for mesh in doc['meshes']:
        attrs=mesh['primitives'][0]['attributes']
        pos,norm,uv=[read(attrs[k]) for k in ('POSITION','NORMAL','TEXCOORD_0')]
        assert np.isfinite(pos).all() and np.allclose(np.linalg.norm(norm,axis=1),1,atol=1e-4)
        assert uv.min()>=0 and uv.max()<=1
        p=pos@mat.T
        v.append(np.c_[p,norm@mat.T,uv])
        for pr in mesh['primitives']:
            faces=read(pr['indices']).reshape(-1,3).astype('i')
            assert faces.max()<len(pos)
            f.append(faces+offset)
            m.extend([pr['material']]*len(faces))
        offset+=len(pos)
    verts=np.vstack(v);faces=np.vstack(f);m=np.array(m)
    print(name,len(verts),len(faces),len(doc['meshes']))
    verts[:,0:2]*=[w*scale,-w*scale]
    verts[:,0:2]+=np.array([w*.5,h*.5])-(verts[:,0:2].max(0)+verts[:,0:2].min(0))*.5
    tri=verts[faces]
    a,b,c=tri[:,0,:2],tri[:,1,:2],tri[:,2,:2]
    det=(b[:,0]-a[:,0])*(c[:,1]-a[:,1])-(b[:,1]-a[:,1])*(c[:,0]-a[:,0])
    low=np.ceil(tri[:,:,:2].min(axis=1)).astype(int).clip([0,0],[w-1,h-1])
    high=np.floor(tri[:,:,:2].max(axis=1)).astype(int).clip([0,0],[w-1,h-1])
    dims=(high-low+1).clip(0,None)
    area=np.prod(dims,axis=1)
    active=np.where((det< -1e-7)&(area>0))[0]
    # Packed z-buffer first, shade only surviving samples.
    depth=np.full(w*h,-1.e5,'f')
    geom=np.zeros((w*h,6),'f')
    for chunk in np.array_split(active,max(1,len(active)//400)):
        counts=area[chunk]
        i=np.repeat(chunk,counts)
        local=np.arange(len(i))-np.repeat(np.cumsum(counts)-counts,counts)
        X=low[i,0]+local%dims[i,0];Y=low[i,1]+local//dims[i,0]
        dx=X-a[i,0];dy=Y-a[i,1]
        u=(dx*(c[i,1]-a[i,1])-dy*(c[i,0]-a[i,0]))/det[i]
        v=(dy*(b[i,0]-a[i,0])-dx*(b[i,1]-a[i,1]))/det[i]
        keep=(u>=-1e-6)&(v>=-1e-6)&(u+v<=1.000001)
        i,u,v,J=i[keep],u[keep],v[keep],(X[keep]+Y[keep]*w)
        if not len(i):continue
        val=np.einsum('ij,ijk->ik',np.c_[1-u-v,u,v],tri[i,:,2:])
        tx=(val[:,-2]*texture.shape[1]).astype(int).clip(0,texture.shape[1]-1)
        ty=(val[:,-1]*texture.shape[0]).astype(int).clip(0,texture.shape[0]-1)
        ok=(m[i]!=1)|(texture[ty,tx,3]>96)
        J,i,val=J[ok],i[ok],val[ok].astype('f')
        np.maximum.at(depth,J,val[:,0])
        ok=val[:,0]>=depth[J]
        geom[J[ok],:5]=val[ok,1:];geom[J[ok],5]=m[i[ok]]
    img=np.empty((h,w,3),'f')
    yy,xx=np.ogrid[0:h,0:w]
    bg=np.exp(-((xx/w-.70)**2*5+(yy/h-.48)**2*4))
    for j in range(3):img[:,:,j]=[.022,.022,.033][j]+bg*[.050,.041,.068][j]
    ids=np.where(depth>-1.e4)[0]
    for j in np.array_split(ids,10):
        q=geom[j];N=q[:,:3];mid=q[:,5].astype(int)
        U=q[:,3];V=q[:,4]
        tex=texture[(V*texture.shape[0]).astype(int),(U*texture.shape[1]).astype(int),:3]/255.
        base=np.zeros_like(tex);em=np.zeros_like(tex)
        for ii,mm in enumerate(doc['materials']):
            k=mid==ii
            pbr=mm['pbrMetallicRoughness']
            base[k]=np.array(pbr['baseColorFactor'][:3])**.4545
            if 'baseColorTexture' in pbr:
                base[k]*=tex[k]
                em[k]=tex[k]**2.2*mm['emissiveFactor'][0]
        X=(j%w)/w-.5;Y=.5-(j//w)/h
        eye=unit(np.c_[-X*.57,-Y*.36,np.ones(len(X))])
        facing=np.clip((N*eye).sum(1),0,1)
        refl=2*facing[:,None]*N-eye
        x,y,z=refl.T
        def gauss(t,s):return np.exp(-(t/s)**2)
        def strip(t,s,col):return gauss(t,s)[:,None]*col
        env=(.24+.17*(y+1))[:,None]*np.array([.88,.87,1.])
        # Area lights and long edge reflections.
        env+=strip(x-.31*y+.32,.21,[1.1,.86,.85])
        env+=strip(y-.61+.29*x,.12,[.71,.60,.60])
        env+=strip(y-.95-.52*x,.036,[2.8,2.25,1.98])
        env+=strip(x+y*.36+.21,.06,[1.2,1.25,1.45])
        env+=strip(x-.91,.10,[5.8,3.4,1.5])
        env+=strip(x+.78,.11,[1.1,3.0,5.8])
        env+=strip(y+.72,.10,[4.5,2.1,1.25])
        env+=strip(z-.06,.15,[3.8,3.4,3.4])
        env+=strip(z+.9,.05,[1.1,.7,1.6])
        edge=((1-facing)**3.1)[:,None]
        rgb=base**2.2
        spec=rgb*(1-edge)+edge
        color=spec*env+rgb*(.07+.08*facing[:,None])+em
        color+=((1-facing)**7)[:,None]*[.4,.3,.3]
        # Soft highlight rolloff
        color=np.where(color>.68,.68+.32*(1-np.exp(-np.maximum(color-.68,0)/.65)),color)
        img.reshape(-1,3)[j]=np.maximum(color,0)**(1/2.2)
    samples=img.reshape(height,S,width,S,3).mean((1,3))
    Image.fromarray(np.clip(samples*255,0,255).astype('uint8')).save(R/(name+suffix+'.png'))
if __name__=='__main__':
    render('LUO_Pipeline')
    render('LUO_Iridescent')
    render('LUO_Iridescent',pitch=145,roll=0,scale=.93,width=1400,height=390,suffix='_Back')
