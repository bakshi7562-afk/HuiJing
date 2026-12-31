"""No network or GPU. Check score/restore invariants, API capability detection and bilingual proof."""
import sys,runpy,tempfile,json,urllib.error,io
from pathlib import Path
from PIL import Image

def ok(test,name):
    if not test:raise AssertionError(name)
    print('PASS',name)

here=Path(__file__).resolve().parent
judge=runpy.run_path(str(here/'judge10.py'))
score=runpy.run_path(str(here/'score13.py'))
job=dict(role='silver hair',reference='ref.png',threshold=72)
def row(*values):
    return dict(file='candidate.png',rows=[[v,'test'] for v in values],score=100,eligible=True)
def grade(x,**settings):
    score['assess'](x,dict(job,**settings))
    return x
for i,lim in [(0,7),(1,6),(2,6),(3,5),(5,5)]:
    vals=[10]*6
    vals[i]=lim-1
    low=grade(row(*vals))
    ok(not low['eligible'] and low['score']>=72 and score['LABELS'][i] in low['reasons'][0],'high total cannot bypass axis '+str(i))
    vals[i]=lim
    ok(grade(row(*vals))['eligible'],'axis boundary '+str(i))
for v in [None,True,float('nan'),float('inf'),11,-1,'9']:
    bad=grade(row(v,10,10,10,10,10))
    ok(not bad['eligible'] and bad['score'] is None,'malformed score '+str(v))
ok(not grade(row(10,10,10,10,10))['eligible'],'row count')
ok(not grade(dict(error='stopped',score=100))['eligible'],'partial exception')
ok(not grade(row(8,8,8,8,8,8),threshold=81)['eligible'],'total threshold')
ok(not grade(row(8,8,8,8,8,8),roleMin=9)['eligible'],'user gate')
ok(grade(row(None,None,None,8,None,8),role='',reference='')['score']==80,'no target or reference')
ok(not grade(row(None,9,9,9,9,9),role='',name10='target')['eligible'],'role name without traits')
ok(not grade(row(None,9,9,9,9,9),role='',standards=['s.png'])['eligible'],'standards require role rating')
ok(grade(row(9,None,None,7,None,7),reference='')['eligible'],'no reference only')
ok(grade(row(None,8,8,8,8,8),role='')['eligible'],'no role only')
ok(judge['parse']('1|9|good\n1|2|bad',True,True)[0][0] is None,'duplicate rating withheld')
winner=row(7,8,8,8,8,8)
loser=row(6,10,10,10,10,10)
ok(score['ranked']([loser,winner],job)[0] is winner,'eligible before better total')
for key,val in [('threshold',101),('roleMin',4),('frameMin',11),('actionMin',False)]:
    try:score['policy']({key:val})
    except ValueError:ok(True,'reject invalid '+key)
    else:raise AssertionError(key)

with tempfile.TemporaryDirectory() as tmp:
    root=Path(tmp)
    jobfile=root/'job.json';jobfile.write_text('{}')
    sys.argv=['local10.py',str(jobfile)]
    m=runpy.run_path(str(here/'local10.py'))['main'].__globals__
    m.update(base='http://127.0.0.1:8188',out=root/'state',cfg=dict(job,count=2))
    folder=root/'candidates';report=root/'review'
    for d in (folder,report,m['out']):d.mkdir()
    for idx,r in enumerate([loser,winner]):
        f=folder/f'draft_{idx+1:02d}.png';f.touch();r['file']=str(f)
    (report/'scores.json').write_text(json.dumps([loser,winner]),encoding='utf8')
    rec=dict(folder=str(folder),scores=str(report),best=loser)
    ok(m['recheck13'](rec)['file']==winner['file'],'recover by reranking entire batch')
    m['cfg']['roleMin']=9
    ok(m['recheck13'](rec) is None,'resume rejects previously selected winner')
    ok(m['best10']([dict(file='not-from-this-run',score=100)],[]) is None,'ignore foreign candidate')
    class HTTP:
        events=[]
        old=False
        boot='one'
        def open(self,request,timeout):
            route=request.selector
            self.events.append((request.get_method(),route))
            if self.old and route.startswith('/api/') or route.endswith('/prompt'):
                raise urllib.error.HTTPError(route,404,'missing',{},io.BytesIO(b'no route'))
            if route.endswith('/system_stats'):return io.BytesIO(b'{"devices":[{"name":"GPU"}]}')
            if route.endswith('/features'):return io.BytesIO(json.dumps({'server_boot_id':self.boot}).encode())
            return io.BytesIO(b'{"name":"sample.png"}')
    http=HTTP();m.update(http=http)
    m['connect_api13']()
    ok(http.events==[('GET','/api/system_stats'),('GET','/api/features')] and m['boot13']=='one','ComfyUI 0.50 handshake')
    for route in ['queue','history/123','view?filename=a.png','object_info/CLIPLoader','free']:
        m['api'](route,{} if route=='free' else None)
        ok(http.events[-1][1]=='/api/'+route,'API '+route)
    sample=root/'blank.png';Image.new('RGB',(20,12)).save(sample)
    m['upload'](sample)
    ok(http.events[-1]==('POST','/api/upload/image'),'multipart prefix')
    try:m['api']('prompt',{})
    except RuntimeError:ok(sum(1 for method,r in http.events if r.endswith('/prompt'))==1,'failed POST never replayed on legacy path')
    else:raise AssertionError()
    http.boot='two'
    try:m['guard_boot13']()
    except RuntimeError as e:ok('重启' in str(e),'restart detected')
    else:raise AssertionError()
    http.old=True
    m['connect_api13']()
    ok(m['endpoint13']('queue').endswith('8188/queue'),'legacy lookup selected via GET')
    m['root']=root
    ok(m['plugins13']({})==[],'no extra plugins for SDXL')
    try:m['plugins13']({'edit4':True})
    except RuntimeError as e:ok('comfyui-krea2edit' in str(e),'missing plugin stops')
    else:raise AssertionError()
    for args,name in [({'edit4':True},'comfyui-krea2edit'),({'pose83':'krea'},'ComfyUI-Krea2-Ostris-Edit')]:
        d=root/'custom_nodes'/name;d.mkdir(parents=True);(d/'__init__.py').touch()
        ok(m['plugins13'](args)==['--whitelist-custom-nodes',name],'only requested plugin '+name)
    sys.argv=['vision82.py',str(sample),str(root/'out.txt'),'meta']
    v=runpy.run_path(str(here/'vision82.py'))
    verify=v['verify_pairs13']
    lines=['props|三个铜铃|three copper bells']
    yes=['check8|props|Y|three copper bells']
    votes=lambda claims,decisions,result:verify(claims,decisions,lambda p:result,{})[0]
    ok(votes(lines,yes,'1|Y')==['pair13|props|Y|三个铜铃|three copper bells'],'pair bound to both languages and field')
    ok(not votes(lines,[],'1|Y'),'missing visual evidence')
    ok(not votes(lines+['props|一只铃|three copper bells'],yes,'1|Y'),'contradictory bilingual evidence')
    ok(not votes(['props|中文|three copper bells'],yes,'1|Y'),'incomplete translation')
    ok('|U|' in votes(lines,yes,'1|Y\n1|Y')[0],'duplicate vote')
    ok(not votes(lines,yes,'2|Y\n1|absolutely'),'out-of-range or invalid vote')
    ok(not verify(lines,yes,lambda p:(_ for _ in ()).throw(RuntimeError()),{})[0],'translation review offline failure')
    ok(not verify(lines,yes,lambda p:'1|Y',{('zh','three copper bells'):'三个铜铃'})[0],'skip known translation')
    geom=['check8|frame|Y|vertical orientation','check8|frame|U|wide format','check8|shot|Y|portrait','check8|scene|Y|landscape']
    checked=list(v['frame13'](geom,(160,90)))
    ok(checked[0]=='check8|frame|N|vertical orientation' and checked[1:]==geom[1:],'pixel evidence only vetoes explicit aspect contradictions')
    ok(list(v['frame13'](['check8|frame|Y|square canvas'],(1,1)))==['check8|frame|Y|square canvas'],'square frame')
