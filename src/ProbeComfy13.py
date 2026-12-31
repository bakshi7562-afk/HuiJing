"""Optional. Local preflight for real installed models. No prompt submission."""
import json,sys,runpy,os,tempfile,asyncio
from pathlib import Path
here=Path(__file__).resolve().parent
sys.argv=['local10.py',str(here/'offline_check.json')]
m=runpy.run_path(str(here/'local10.py'))['main'].__globals__
failures=0
for control in ['','k4_','k9_']:
    print('Checking',control or 'SDXL',flush=True)
    data=json.loads((here/('offline_'+control+'draft.json')).read_text(encoding='utf-8-sig'))
    data.update(mode='check',external=False)
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as t:
        m.update(cfg=data,out=Path(t),proc=None)
        try:
            m['main']()
            assert m['prefix13']=='/api/'
            assert 'queue_pending' in m['api']('queue')
            assert m['api']('history/rc13-missing')=={}
            if not control and m['proc'] is not None:
                # Only our disposable offline service may receive this blank image round trip.
                assert m['boot13'] and m['bootRoute13']=='features'
                owned=m['proc']
                try:
                    m['proc']=None
                    async def ws():
                        import aiohttp
                        async with aiohttp.ClientSession(trust_env=False) as client:
                            endpoint=m['base'].replace('http:','ws:')+'/ws?clientId='+m['watch'].client
                            async with client.ws_connect(endpoint,timeout=5) as channel:
                                assert (await channel.receive_json(timeout=6))['type']=='status'
                    asyncio.run(ws())
                    name=m['upload'](here/'demo7.png')
                    g={'1':m['load'](name),'2':m['save'](1,'smoke13')}
                    result=m['run'](g,'2','smoke13')
                    from PIL import Image
                    with Image.open(result) as im:assert im.size==(256,144)
                    m['api']('free',{'unload_models':True,'free_memory':True})
                    print('PASS isolated /api upload, prompt, history, view, free, boot ID and /ws',flush=True)
                finally:m['proc']=owned
            print('PASS',control or 'SDXL',flush=True)
        except Exception as e:
            log=Path(t)/'server.log'
            if log.exists():print(log.read_text(errors='ignore')[-1500:])
            failures+=1
            print('FAIL',control or 'SDXL',repr(e),flush=True)
        finally:
            p=m['proc']
            if p and p.poll() is None:
                p.terminate()
                p.wait(timeout=20)

if failures:raise SystemExit(1)
