"""Optional. Score one prior local pair and inspect that candidate with a disposable test lexicon."""
import sys,os,json,shutil,tempfile,subprocess
from pathlib import Path
base=Path(__file__).resolve().parent
for p in (Path.home()/'Pictures'/'Huijing').glob('*/job.json'):
    data=json.loads(p.read_text(encoding='utf-8-sig'))
    if data.get('mode')!='judge' or not data.get('reference') or not data.get('role'):continue
    if not all(Path(f).exists() for f in [data['files'][0],data['reference']]):continue
    with tempfile.TemporaryDirectory() as t:
        out=Path(t)
        def invoke(script,*args):
            with (out/(script+'.trace')).open('wb') as log:
                res=subprocess.run([sys.executable,'-I','-B','-X','utf8',str(base/script),*args],cwd=t,creationflags=subprocess.CREATE_NO_WINDOW,env=dict(os.environ,NUMBA_CACHE_DIR=str(out/'numba')),stdout=log,stderr=log,timeout=380)
                if res.returncode:raise RuntimeError(script+" returned an error")
        data['files']=data['files'][:1]
        cfg=out/'job.json';cfg.write_text(json.dumps(data),encoding='utf8')
        invoke('judge10.py',str(cfg))
        rated=json.loads((out/'scores.json').read_text(encoding='utf8'))[0]
        print('Ratings',rated.get('score'),rated.get('eligible'),rated.get('reasons'),[r[0] for r in rated.get('rows',[])],flush=True)
        result=out/'out.txt'
        invoke('vision82.py',data['files'][0],str(result))
        raw=result.read_text(encoding='utf8')
        print('Review markers',raw.count("review11|"),'image claims',raw.count("check8|"),'pair checks',raw.count("pair13|"),flush=True)
        if raw.startswith('ERROR'):print(raw[:250]);raise RuntimeError()
        print(raw.splitlines()[-1][:300])
        if (base/'Huijing-1.0.6.exe').exists():
            subprocess.run([str(base/'Huijing-1.0.6.exe'),'--testLive13'],cwd=t,creationflags=subprocess.CREATE_NO_WINDOW,check=True,timeout=30)
            stats=(out/'live13.log').read_text(encoding='utf-8-sig')
            print(stats)
            assert 'unsupported auto picks 0 / unsupported learned 0' in stats and 'review11|visual|1' in raw
        break
else:print('No readable local image pair')