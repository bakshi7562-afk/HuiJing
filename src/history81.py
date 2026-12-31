import collections,json,os,re,sys
from pathlib import Path
from PIL import Image
def nodes(g,link,keys):
    todo=[link]
    seen=set()
    while todo:
        l=todo.pop()
        if not isinstance(l,list) or not l or str(l[0]) in seen:continue
        k=str(l[0]);seen.add(k)
        n=g.get(k,{})
        yield n
        todo.extend(v for name,v in n.get("inputs",{}).items() if name in keys)
def pairs(g):
    for node in g.values():
        i=node.get("inputs",{})
        if not all(k in i for k in ("positive","model","negative")):continue
        models=[n["inputs"]["lora_name"].replace("/","\\").lower() for n in nodes(g,i["model"],{"model","model1","model2"}) if "lora_name" in n.get("inputs",{}) and n["inputs"].get("strength_model",1)!=0]
        if len(models)!=1:continue
        words=set()
        for n in nodes(g,i["positive"],{"positive","conditioning","conditioning_1","conditioning_2","conditioning_to","conditioning_from"}):
            for field in ("text","text_g","text_l"):
                s=n.get("inputs",{}).get(field)
                if isinstance(s,str):
                    words.update(t.strip() for t in re.split("[,，\r\n]",s) if 0<len(t.strip())<=90)
        if words:yield models[0],words
def output_files24(root,private=False):
    """Restrict discovery to the active output tree before opening any PNG."""
    def linked(p):
        return p.is_symlink() or getattr(os.path,"isjunction",lambda _:False)(p)
    start=Path(root)
    if private:
        start=start/'HJPrivate24'
        if linked(start):return
    for folder,dirs,files in os.walk(start):
        base=Path(folder)
        dirs[:]=[d for d in dirs if d.casefold()!='hjprivate24' and not linked(base/d)]
        for name in files:
            if name.lower().endswith('.png') and not linked(base/name):
                yield base/name

def scan(root):
    out=collections.defaultdict(collections.Counter)
    if not os.path.isdir(root):raise FileNotFoundError(root)
    for path in output_files24(root,os.environ.get('HUIJING_ADULT24')=='1'):
        try:
            with Image.open(path) as im:g=json.loads(im.info.get("prompt","{}"))
            found=collections.defaultdict(set)
            for k,words in pairs(g):found[k].update(words)
            for k,words in found.items():out[k].update(words|{""})
        except (OSError,ValueError,TypeError,AttributeError,IndexError,KeyError,RecursionError,Image.DecompressionBombError):continue
    return {k:{"":v[""],**{word:n for word,n in v.most_common(300) if word}} for k,v in out.items()}
def workflow_graph(data):
    if 'nodes' not in data:return data  # API export
    links={}
    for l in data.get('links',[]):
        if isinstance(l,list) and len(l)>=5:links[l[0]]=[str(l[1]),l[2]]
    g={}
    for n in data['nodes']:
        if n.get('mode',0) in (2,4):continue
        kind=n['type']
        v={i['name']:links[i['link']] for i in n.get('inputs',[]) if i.get('link') in links}
        w=n.get('widgets_values') or []
        if kind in ('LoraLoader','LoraLoaderModelOnly') and len(w)>=2 and 'lora_name' not in v:
            v.update(lora_name=w[0],strength_model=w[1])
        if kind=='CLIPTextEncode' and w and 'text' not in v:v['text']=w[0]
        g[str(n['id'])]=dict(class_type=kind,inputs=v)
    return g

def workflows(folder):
    result=collections.defaultdict(collections.Counter)
    from pathlib import Path
    for p in sorted(Path(folder).glob('*.json'))[:1000]:
        try:
            if p.is_symlink() or not p.is_file() or p.stat().st_size>4000000:continue
            found=collections.defaultdict(set)
            for k,words in pairs(workflow_graph(json.loads(p.read_text('utf-8-sig')))):
                found[k].update(words)
            for k,words in found.items():result[k].update(words)
        except (OSError,ValueError,TypeError,AttributeError,IndexError,KeyError,RecursionError):continue
    return {k:dict(v.most_common(400)) for k,v in result.items()}

if __name__=="__main__":
    print(json.dumps((workflows if '--workflows' in sys.argv[2:] else scan)(sys.argv[1])))
