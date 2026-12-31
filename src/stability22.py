"""Checks shared by the local queue, stage handoffs and interruption recovery."""
from pathlib import Path
from PIL import Image
import hashlib,json,os,tempfile

def digest(path):
    h=hashlib.sha256()
    with Path(path).open('rb') as f:
        for b in iter(lambda:f.read(1024*1024),b''):h.update(b)
    return h.hexdigest()

def signature(value):
    body=json.dumps(value,ensure_ascii=False,sort_keys=True,separators=(',',':'),allow_nan=False)
    return hashlib.sha256(body.encode('utf8')).hexdigest()

def intent(job):
    # The release switch and acknowledgement apply only to this attempt.
    return {k:v for k,v in job.items() if k not in ('resume10','release10','confirmed22')}

def inputs(job):
    paths=set(job.get('standards') or [])
    if job.get('reference'):paths.add(job['reference'])
    if job.get('source') and (job.get('mask84') or job.get('canny') or job.get('adapter10')):paths.add(job['source'])
    return {p:digest(p) for p in sorted(paths)}

def job_key(job,home,code,images):
    return signature([intent(job),os.path.normcase(str(home)),os.path.normcase(str(code)),images])

def unresolved22(previous,last):
    # A forced exit can leave the worker's receipt newer than progress.json.
    found=previous.get('uncertain22')
    for stage in ('draft0','draft1','draft2','wai','final'):
        receipt=last.with_name(last.name+'_'+stage)/'inflight22.json'
        if not receipt.exists():continue
        try:
            record=json.loads(receipt.read_text('utf-8-sig'))
            token=record['token']
            if not isinstance(token,str) or len(token)!=32 or any(c not in '0123456789abcdef' for c in token):
                raise ValueError()
        except (ValueError,KeyError,TypeError,OSError) as e:
            raise RuntimeError('提交记录损坏，无法自动续跑。请核对本机队列及历史。') from e
        if found is not None and found.get('token')!=token:
            raise RuntimeError('提交记录冲突，请先核对本机队列及历史。')
        found=record
    return found

def verify_previous(previous,last,job,key):
    if not isinstance(previous,dict):raise RuntimeError('进度格式无法识别')
    if 'jobKey22' in previous:
        if previous['jobKey22']!=key:
            raise RuntimeError('任务、模型目录或参考图片已经改变，无法续跑。请恢复原设置或另建任务。')
    else:
        # Old queues stored the exact submitted job alongside progress.json.
        record=last/'job.json'
        if not record.is_file():raise RuntimeError('旧任务缺少原始 job.json，无法核对续跑参数')
        old=json.loads(record.read_text('utf-8-sig'))
        if not isinstance(old,dict) or intent(old)!=intent(job):
            raise RuntimeError('旧任务参数和队列不一致，请核对任务记录')
    runs=previous.get('runs')
    if not isinstance(runs,list) or len(runs)>int(job['retry'])+1:
        raise RuntimeError('历史批次数不正确，已停止续跑')
    seen=set()
    for i,rec in enumerate(runs):
        seed=(int(job['seed'])+i*int(job['count']))%2**64
        if not isinstance(rec,dict) or type(rec.get('seed'))!=int or rec['seed']!=seed:
            raise RuntimeError('历史批次的种子顺序不一致')
        folder=Path(rec['folder']).resolve()
        if folder in seen or folder.parent!=last.resolve().parent:raise RuntimeError('批次目录重复或已变更')
        seen.add(folder)
        if 'jobKey22' in previous and (not rec.get('hash16') or not rec.get('report16')):
            raise RuntimeError('缺少历史批次校验记录')
    if previous.get('pending') and (previous.get('partial20') or not previous.get('pending16')):
        raise RuntimeError('待评估批次的进度不完整')
    if (previous.get('pending') or previous.get('partial20')) and len(runs)>int(job['retry']):
        raise RuntimeError('待恢复批次超过重试上限')
    if previous.get('pending') and Path(previous['pending']).resolve() in seen:
        raise RuntimeError('待评估目录已经评过分，拒绝重复入选')
    receipt=unresolved22(previous,last)
    if receipt is not None:
        token=receipt.get('token')
        if not token or job.get('confirmed22')!=token:
            raise RuntimeError('上次提交状态未知，请先核对本机 ComfyUI 队列及历史，再确认是否续跑。')

def verify_png(path,size=None):
    path=Path(path)
    if path.is_symlink():raise RuntimeError('输出文件不能是链接')
    try:
        with Image.open(path) as img:
            if img.format!='PNG' or img.width*img.height>64000000:raise ValueError('invalid PNG')
            if size and img.size!=tuple(size):raise ValueError('wrong dimensions')
            img.verify()
        with Image.open(path) as img:img.load()
    except (OSError,ValueError,SyntaxError,Image.DecompressionBombError) as e:
        raise RuntimeError('输出 PNG 不完整或尺寸不符，请核对本机输出 · '+path.name) from e

def publish_png(dst,content=None,source=None,size=None):
    # Validate before the image can appear in the gallery. Never replace an existing image.
    import shutil
    with tempfile.NamedTemporaryFile(dir=dst.parent,suffix='.part',delete=False) as f:
        temp=Path(f.name)
    try:
        if source is not None:shutil.copyfile(source,temp)
        else:temp.write_bytes(content)
        verify_png(temp,size)
        if os.name=='nt':temp.rename(dst)  # Windows rename fails when dst exists.
        else:os.link(temp,dst)
    finally:temp.unlink(missing_ok=True)

def up_record(path,task):
    verify_png(path,(task['width'],task['height']))
    return dict(file=str(path),hash=digest(path),winner=task['source'],model=task['upscale17'])

def reuse_up(record,task,parent):
    if not isinstance(record,dict) or record.get('winner')!=task['source'] or record.get('model')!=task['upscale17']:return None
    p=Path(record['file'])
    if p.name!='up.png' or p.resolve().parent.parent!=parent.resolve() or p.is_symlink():return None
    if digest(p)!=record['hash']:return None
    verify_png(p,(task['width'],task['height']))
    return p
