# 배포용 차분 1: 바뀐 항목마다 '압축을 푼 원본(+일본어판 원본 그림)'과의 차분을 만든다 -> work/rel/<묶음>_<항목>.bin, work/rel/index.json
# 원본은 backup(설치 때 보관한 순정)에서 읽는다. 게임 자료는 차분에 들어가지 않고 새로 그린 부분만 글자 그대로 남는다.
import sys,glob,struct,time; sys.path.insert(0,'tools'); sys.path.insert(0,'../_work/kpkg')
from common import *
import nep
G=nep.ROOT; D=G.replace('masterWin64','DLC')
def path(a,root=G):
    d='DLC' if a>100 else 'masterWin64'; n='GxArchivedFile%03d.dat'%a; b='backup/resource/%s/%s'%(d,n)
    return b if os.path.exists(b) else os.path.join(D if a>100 else G,n)
nep.arc_path=path; C={}
def arc(a):
    if a not in C: C[a]=nep.Arc(a)
    return C[a]
nep.arc=arc
import kpkg
def one(j):
    dst,src,p=j; new=open(p,'rb').read(); refs=[dst]+([src] if src and src!=dst else []); base=b''.join(nep.body(arc(a).raw(i)) for a,i in refs)
    d=kpkg.delta(base,new,32); assert kpkg.apply(base,d)==new; lit=0; q=8
    while q<len(d):
        if d[q]==67: q+=9
        else: l,=struct.unpack_from('<I',d,q+1); lit+=l; q+=5+l
    open('work/rel/%d_%d.bin'%dst,'wb').write(d); raw=arc(dst[0]).raw(dst[1]); bilz=raw[0x80:0x84]==b'BILZ'
    return dst,refs,bilz,len(new),lit,len(d)
if __name__=='__main__':
    from concurrent.futures import ProcessPoolExecutor
    t=time.time(); import build_img; jobs,_,_=build_img.plan(); S={d:v[1] for d,v in jobs.items()}; J_=[]
    for k in('ent','img','dlc'):
        for p in glob.glob('build/%s/*.body'%k):
            d=tuple(map(int,os.path.basename(p)[:-5].split('_'))); J_.append((d,S[d] if k=='img' else None,p))
    J_+=[((63,i),None,'build/font/63_%d.bin'%i) for i in(5763,5764,5765)]
    J_.sort(key=lambda x:-os.path.getsize(x[2])); print(len(J_),round(time.time()-t),flush=True)
    with ProcessPoolExecutor(20) as ex: R=list(ex.map(one,J_))
    json.dump(R,open('work/rel/index.json','w')); print('새 본문',sum(r[3] for r in R),'글자 그대로',sum(r[4] for r in R),'차분',sum(r[5] for r in R),round(time.time()-t),'초')
    for r in sorted(R,key=lambda r:-r[4])[:12]: print(r)
