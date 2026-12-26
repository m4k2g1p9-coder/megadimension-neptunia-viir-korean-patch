# 배포 묶음 2: work/rel 차분 -> release/main/data.zip(본문·그림, 실행 파일), release/movie/data.zip(동영상)
#   gdat : 묶음별 차분 자료와 C# 도구로 배포판 묶음을 만들어 release/arcs 에 두고, 모든 항목을 풀어 build 결과와 대조한 뒤 해시를 적는다
#   main : data.zip 작성    movie : 동영상 차분과 data.zip 작성
import sys,struct,zipfile,hashlib,subprocess,glob,time; sys.path.insert(0,'tools')
from release_delta import *
from concurrent.futures import ProcessPoolExecutor,ThreadPoolExecutor
GAME='F:/Steam/steamapps/common/Megadimension Neptunia VIIR/'
KW={'detect':'resource/bin/v2r.exe','steam_dir':'Megadimension Neptunia VIIR','process':'v2r','format':'B4K1'}
def rel(a): return 'resource/%s/GxArchivedFile%03d.dat'%('DLC' if a>100 else 'masterWin64',a)
def sha(p):
    h=hashlib.sha256()
    with open(p,'rb') as f:
        while b:=f.read(1<<24): h.update(b)
    return h.hexdigest()
def SRC(a,i): return next(p for p in('build/%s/%d_%d.body'%(d,a,i) for d in('ent','img','dlc')) if os.path.exists(p)) if not(a==63 and i in(5763,5764,5765)) else 'build/font/63_%d.bin'%i
def packs():
    R=json.load(open('work/rel/index.json')); by=collections.defaultdict(list)
    for r in R: by[r[0][0]].append(r)
    X={}
    for a,L in sorted(by.items()):
        ex=sorted({x[0] for r in L for x in r[1]}-{a}); ix={a:0,**{b:k+1 for k,b in enumerate(ex)}}; o=[struct.pack('<I',len(L))]
        for r in sorted(L,key=lambda r:r[0][1]):
            d=open('work/rel/%d_%d.bin'%tuple(r[0]),'rb').read(); o.append(struct.pack('<2I',r[0][1],len(r[1]))+b''.join(struct.pack('<2I',ix[x[0]],x[1]) for x in r[1])+struct.pack('<I',len(d))+d)
        open('work/rel/arc%03d.gd'%a,'wb').write(b''.join(o)); X[a]=ex
    return X
def same(a):
    N=nep.Arc.__new__(nep.Arc); f=open('release/arcs/%03d.dat'%a,'rb'); m,n=struct.unpack('<4sI',f.read(8)); t=struct.unpack('<%dI'%(2*n),f.read(8*n)); O=arc(a); ch={r[0][1] for r in json.load(open('work/rel/index.json')) if r[0][0]==a}
    b=open('build/out/'+rel(a),'rb'); b.read(8); u=struct.unpack('<%dI'%(2*n),b.read(8*n)); pos=8+8*n; assert m==b'GDAT' and n==len(O)
    for i in range(n):
        assert t[2*i]==pos; pos+=t[2*i+1]; f.seek(t[2*i]); x=f.read(t[2*i+1])
        if i in ch:
            b.seek(u[2*i]); y=b.read(u[2*i+1]); assert x[:0x80]==y[:0x80] and x[0x8c:0x90]==y[0x8c:0x90] and nep.body(x)==nep.body(y)==open(SRC(a,i),'rb').read(),(a,i)
        else: assert x==O.raw(i),(a,i)
    assert f.seek(0,2)==pos; return a,n,len(ch),pos,sha('release/arcs/%03d.dat'%a)
def movie(j):   # 압축한 뒤 원본과 XOR: 원본 파일이 있어야만 복원된다
    import zlib,numpy as np
    k,a,b=j; n=open('media/out/'+a,'rb').read(); o=open('backup/resource/finalizedWin64/'+b,'rb').read(); c=zlib.compressobj(6,zlib.DEFLATED,-15); d=np.frombuffer(c.compress(n)+c.flush(),'u1'); x=d^np.resize(np.frombuffer(o,'u1'),len(d))
    open('work/rel/mv%02d.bin'%k,'wb').write(x.tobytes()); g='resource/finalizedWin64/'+b
    return {'file':g,'kind':'replace','base':g,'base_sha256':hashlib.sha256(o).hexdigest(),'transform':'xor','base_raw_sha256':None,'patched_sha256':hashlib.sha256(n).hexdigest(),'patched_size':len(n),'delta':'d/%02d.bin'%k}
if __name__=='__main__':
    t0=time.time(); W=sys.argv[1]
    if W=='gdat':
        X=packs(); os.makedirs('release/arcs',exist_ok=True); [os.remove(p) for p in glob.glob('release/arcs/*.dat')]
        ps='$ErrorActionPreference="Stop"; Add-Type -TypeDefinition ("using System;`nusing System.IO;`n"+[IO.File]::ReadAllText("..\\_work\\kpkg\\gdat.cs"))\n[IO.Directory]::SetCurrentDirectory((Get-Location).Path)\n'
        for a,ex in X.items(): ps+='$t=Get-Date; $s=[IO.File]::OpenRead("work/rel/arc%03d.gd"); [KoGdat]::Build("%s",[string[]]@(%s),$s,"release/arcs/%03d.dat"); $s.Dispose(); "%d $([int]((Get-Date)-$t).TotalSeconds)s"\n'%(a,path(a),','.join('"%s"'%path(b) for b in ex),a,a)
        open('work/rel/run.ps1','w',encoding='utf-8-sig').write(ps)
        r=subprocess.run(['powershell','-NoProfile','-ExecutionPolicy','Bypass','-File','work/rel/run.ps1'],capture_output=True,creationflags=0x08000000); print(r.returncode,r.stdout.decode('cp949','replace').replace('\r\n',' ')[-900:],r.stderr.decode('cp949','replace')[-1500:]); print(round(time.time()-t0),'초',flush=True); assert r.returncode==0
        with ProcessPoolExecutor(10) as ex: S=list(ex.map(same,X))
        json.dump({a:[X[a],n,c,z,h] for a,n,c,z,h in S},open('work/rel/arcs.json','w')); print('대조 통과',len(S),'묶음, 바뀐 항목',sum(s[2] for s in S),'크기',sum(s[3] for s in S),round(time.time()-t0),'초')
    if W=='main':
        A={int(k):v for k,v in json.load(open('work/rel/arcs.json')).items()}; ref=sorted({*A,*(b for v in A.values() for b in v[0])})
        with ThreadPoolExecutor(8) as ex: H=dict(zip(ref,ex.map(lambda a:sha(path(a)),ref)))
        rows=[]; os.makedirs('release/main',exist_ok=True)
        with zipfile.ZipFile('release/main/data.zip','w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
            for a,(ex_,n,c,size,h) in sorted(A.items()):
                z.write('work/rel/arc%03d.gd'%a,'d/%03d.bin'%a); r={'file':rel(a),'kind':'replace','base':rel(a),'base_sha256':H[a],'transform':'gdat','base_raw_sha256':None,'patched_sha256':h,'patched_size':size,'delta':'d/%03d.bin'%a,'extra':[{'file':rel(b),'sha256':H[b]} for b in ex_]}
                if a>100: r['optional']=True
                rows.append(r)
            e='resource/bin/v2r.exe'; o=open('backup/'+e,'rb').read(); n=open('build/out/'+e,'rb').read(); d=kpkg.delta(o,n); assert kpkg.apply(o,d)==n; z.writestr('d/exe.bin',d)
            rows.append({'file':e,'kind':'replace','base':e,'base_sha256':kpkg.sha(o),'transform':None,'base_raw_sha256':None,'patched_sha256':kpkg.sha(n),'patched_size':len(n),'delta':'d/exe.bin'}); print('exe 차분',len(d))
            z.writestr('manifest.json',json.dumps({'name':'neptunia-viir','title':'신차원게임 넵튠 VIIR 한글패치',**KW,'files':rows},ensure_ascii=False,indent=1))
        print('파일',len(rows),'data.zip',os.path.getsize('release/main/data.zip'),round(time.time()-t0),'초')
    if W=='movie':
        L_=[l.split('\t')[:2] for l in open('media/out/apply.tsv',encoding='utf-8').read().split('\n')[1:] if l]; assert len(L_)==14
        with ProcessPoolExecutor(7) as ex: rows=list(ex.map(movie,[(k,a,b) for k,(a,b) in enumerate(L_)]))
        os.makedirs('release/movie',exist_ok=True)
        with zipfile.ZipFile('release/movie/data.zip','w',zipfile.ZIP_STORED) as z:
            for r in rows: z.write('work/rel/mv'+r['delta'][2:],r['delta'])
            z.writestr('manifest.json',json.dumps({'name':'neptunia-viir-movie','title':'신차원게임 넵튠 VIIR 한글패치 (동영상)',**KW,'backup':'_ko_patch_backup_movie','files':rows},ensure_ascii=False,indent=1))
        print('파일',len(rows),'data.zip',os.path.getsize('release/movie/data.zip'),round(time.time()-t0),'초')
