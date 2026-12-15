import math, random
N=64; SIZE=250.0; HALF_DIAG=0.5*math.sqrt(2*SIZE*SIZE)
PHI=0.5*(-1+math.sqrt(5)); RANGE=math.radians(45); PREC=math.radians(2)
def path_len(p): return sum(math.dist(p[i-1],p[i]) for i in range(1,len(p)))
def resample(pts,n=N):
    I=path_len(pts)/(n-1); D=0; out=[pts[0]]; p=list(pts); i=1
    while i<len(p):
        d=math.dist(p[i-1],p[i])
        if D+d>=I and d>0:
            t=(I-D)/d; q=(p[i-1][0]+t*(p[i][0]-p[i-1][0]),p[i-1][1]+t*(p[i][1]-p[i-1][1]))
            out.append(q); p.insert(i,q); D=0
        else: D+=d
        i+=1
    while len(out)<n: out.append(p[-1])
    return out[:n]
def centroid(p): return (sum(x for x,_ in p)/len(p),sum(y for _,y in p)/len(p))
def rotate(p,a):
    c=centroid(p);co,si=math.cos(a),math.sin(a)
    return [((x-c[0])*co-(y-c[1])*si+c[0],(x-c[0])*si+(y-c[1])*co+c[1]) for x,y in p]
def ind_angle(p):
    c=centroid(p); return math.atan2(c[1]-p[0][1],c[0]-p[0][0])
def scale(p):
    xs=[x for x,_ in p];ys=[y for _,y in p]
    w=max(max(xs)-min(xs),1e-6);h=max(max(ys)-min(ys),1e-6)
    # uniform scaling when one side is tiny (1D-ish gestures)
    if min(w,h)/max(w,h)<0.3: w=h=max(w,h)
    return [(x*SIZE/w,y*SIZE/h) for x,y in p]
def translate(p):
    c=centroid(p); return [(x-c[0],y-c[1]) for x,y in p]
def normalize(pts):
    p=resample(pts); p=rotate(p,-ind_angle(p)); p=scale(p); return translate(p)
def path_dist(a,b): return sum(math.dist(a[i],b[i]) for i in range(len(a)))/len(a)
def dist_at(p,t,a): return path_dist(rotate(p,a),t)
def best(p,t):
    a,b=-RANGE,RANGE
    x1=PHI*a+(1-PHI)*b; f1=dist_at(p,t,x1); x2=(1-PHI)*a+PHI*b; f2=dist_at(p,t,x2)
    while abs(b-a)>PREC:
        if f1<f2: b=x2;x2=x1;f2=f1;x1=PHI*a+(1-PHI)*b;f1=dist_at(p,t,x1)
        else: a=x1;x1=x2;f1=f2;x2=(1-PHI)*a+PHI*b;f2=dist_at(p,t,x2)
    return min(f1,f2)
def recognize(pts,templates):
    p=normalize(pts); bn,bd=None,1e9
    for name,t in templates:
        d=best(p,t)
        if d<bd: bd,bn=d,name
    return bn,1-bd/HALF_DIAG

# templates (y up)
def poly(vs,per=20):
    out=[]
    for i in range(len(vs)-1):
        for k in range(per): t=k/per; out.append((vs[i][0]+t*(vs[i+1][0]-vs[i][0]),vs[i][1]+t*(vs[i+1][1]-vs[i][1])))
    out.append(vs[-1]); return out
def circle(start,cw,n=64):
    s=-1 if cw else 1
    return [(math.cos(start+s*2*math.pi*i/n),math.sin(start+s*2*math.pi*i/n)) for i in range(n+1)]
TRI=[(0,1),(0.866,-0.5),(-0.866,-0.5)]
def templates_raw():
    T=[]
    for st in [90,0,180,270]:
        for cw in [True,False]: T.append(("Shield",circle(math.radians(st),cw)))
    for i in range(3):
        v=TRI[i:]+TRI[:i]; T.append(("Fire",poly(v+[v[0]]))); r=list(reversed(v)); T.append(("Fire",poly([r[-1]]+r)))
    T.append(("Lightning",poly([(0,1),(1,1),(0,0),(1,0)])))
    T.append(("Lightning",poly([(1,0),(0,0),(1,1),(0,1)])))
    return T
TEMPL=[(n,normalize(p)) for n,p in templates_raw()]

def noisy(pts,amp,rot,sx,sy):
    co,si=math.cos(rot),math.sin(rot); out=[]
    ph=random.random()*6
    for i,(x,y) in enumerate(pts):
        x*=sx;y*=sy; x,y=x*co-y*si,x*si+y*co
        x+=amp*math.sin(i*0.3+ph)+random.gauss(0,amp*0.3); y+=amp*math.cos(i*0.23+ph)+random.gauss(0,amp*0.3)
        out.append((x,y))
    return out
random.seed(1)
tests={"Shield":lambda: circle(random.uniform(0,6.28),random.random()<.5),
       "Fire":lambda: (lambda v:poly(v+[v[0]]))(random.choice([TRI,TRI[1:]+TRI[:1],list(reversed(TRI))])),
       "Lightning":lambda: poly([(0,1),(1,1),(0,0),(1,0)])}
for amp in [0.03,0.08,0.12]:
    ok=tot=0; scores=[]
    for name,g in tests.items():
        for _ in range(60):
            r,s=recognize(noisy(g(),amp,random.uniform(-.4,.4),random.uniform(.7,1.3),random.uniform(.7,1.3)),TEMPL)
            ok+= r==name; tot+=1; scores.append(s)
    print(amp, ok/tot, round(min(scores),2), round(sum(scores)/len(scores),2))
# random scribble rejection
sc=[recognize([(random.random(),random.random()) for _ in range(30)],TEMPL)[1] for _ in range(50)]
print("scribble max",round(max(sc),2),"mean",round(sum(sc)/len(sc),2))
