import re,sys,json,math
import numpy as np
def load(path):
    s=open(path,encoding='utf-8').read()
    docs=re.split(r'\n--- !u!',s)
    objs={}
    for d in docs:
        m=re.match(r'(\d+) &(-?\d+)( stripped)?',d)
        if not m: continue
        objs[m.group(2)]=(int(m.group(1)),d)
    return objs
def vec(d,key):
    m=re.search(key+r': \{x: ([-\de.]+), y: ([-\de.]+), z: ([-\de.]+)(?:, w: ([-\de.]+))?\}',d)
    if not m: return None
    return [float(x) for x in m.groups() if x is not None]
def qmul(a,b):
    x1,y1,z1,w1=a; x2,y2,z2,w2=b
    return [w1*x2+x1*w2+y1*z2-z1*y2, w1*y2-x1*z2+y1*w2+z1*x2, w1*z2+x1*y2-y1*x2+z1*w2, w1*w2-x1*x2-y1*y2-z1*z2]
def qrot(q,v):
    x,y,z,w=q
    u=np.array([x,y,z]); v=np.array(v)
    return (2*np.dot(u,v)*u+(w*w-np.dot(u,u))*v+2*w*np.cross(u,v)).tolist()
def build(objs):
    names={}; comps={}
    for fid,(t,d) in objs.items():
        if t==1:
            n=re.search(r'm_Name: (.*)',d); names[fid]=n.group(1).strip() if n else ''
            comps[fid]=re.findall(r'component: \{fileID: (-?\d+)\}',d)
    tr={}
    for fid,(t,d) in objs.items():
        if t in (4,224):
            g=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',d)
            p=re.search(r'm_Father: \{fileID: (-?\d+)\}',d)
            tr[fid]=dict(go=g.group(1) if g else None,parent=p.group(1) if p else '0',
                pos=vec(d,'m_LocalPosition') or [0,0,0],rot=vec(d,'m_LocalRotation') or [0,0,0,1],scl=vec(d,'m_LocalScale') or [1,1,1],t=t)
    go2tr={v['go']:k for k,v in tr.items()}
    cache={}
    def world(tid):
        if tid in cache: return cache[tid]
        t=tr[tid]
        if t['parent'] in tr:
            pp,pr,ps=world(t['parent'])
            sp=[t['pos'][i]*ps[i] for i in range(3)]
            p=[a+b for a,b in zip(pp,qrot(pr,sp))]
            r=qmul(pr,t['rot']); s=[ps[i]*t['scl'][i] for i in range(3)]
        else:
            p,r,s=t['pos'],t['rot'],t['scl']
        cache[tid]=(p,r,s); return cache[tid]
    def path(go):
        out=[]; g=go
        while g in names:
            out.append(names[g]); t=go2tr.get(g)
            if not t or tr[t]['parent'] not in tr: break
            g=tr[tr[t]['parent']]['go']
        return '/'.join(reversed(out))
    return names,comps,tr,go2tr,world,path
