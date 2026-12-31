"""Shared local runtime. Paths come only from the parent application, never imported jobs."""
import os,sys,time,json,platform,importlib.util
from pathlib import Path

def local_socket22(event,args):
    """Only numeric loopback addresses for the Python drawing workers."""
    if event in ('socket.bind','socket.connect','socket.sendto','socket.sendmsg'):
        address=args[1]
        if address is None and event=='socket.sendmsg':return
        host=address[0] if isinstance(address,tuple) and address else None
    elif event in ('socket.getaddrinfo','socket.gethostbyname','socket.gethostbyaddr'):
        host=args[0]
    elif event=='socket.getnameinfo':
        host=args[0][0]
    else:return
    if host not in ('127.0.0.1','::1',b'127.0.0.1',b'::1'):
        raise PermissionError('绘图进程仅允许本机回环通信')

def offline22():
    # Process-local only. Leave the user's own 8188 server and global proxy untouched.
    os.environ.update(HF_HUB_OFFLINE='1',TRANSFORMERS_OFFLINE='1',DO_NOT_TRACK='1',
        HF_HUB_DISABLE_TELEMETRY='1',DOTNET_CLI_TELEMETRY_OPTOUT='1',
        APPLICATIONINSIGHTS_DISABLE_TELEMETRY='true',DISABLE_TELEMETRY='1')
    for name in ('HTTP_PROXY','HTTPS_PROXY','ALL_PROXY','NO_PROXY'):
        value='127.0.0.1,::1' if name=='NO_PROXY' else 'http://127.0.0.1:1'
        os.environ[name]=os.environ[name.lower()]=value
    sys.addaudithook(local_socket22)

def paths20():
    home=Path(os.environ.get('HUIJING_BASE20') or r'D:\AI\ComfyUI')
    code=Path(os.environ.get('HUIJING_CODE20') or home)
    return home,code

def low20():
    return os.environ.get('HUIJING_PROFILE20')=='compact'

def flags20(home,code):
    args=['--lowvram','--reserve-vram','1.0'] if low20() else ['--reserve-vram','3']
    if home!=code:args+=['--base-directory',str(home)]
    return args

def wait20(torch,folder=None,sleep=time.sleep):
    if not torch.cuda.is_available():return
    # 8188 releases asynchronously even on a high-memory device. Check first,
    # only wait on a temporary shortage and keep the same memory floor.
    steps=12
    for i in range(steps+1):
        if folder is not None and (Path(folder)/'stop').exists():raise InterruptedError('已取消显存等待')
        free,total=(int(n)//(1024**2) for n in torch.cuda.mem_get_info())
        if free>=5700:return
        if i==steps or total<5700:
            raise RuntimeError(f'本机可用显存 {free} / {total} MiB，视觉模型需要至少 5700 MiB。请释放空闲模型后重新运行。')
        if i==0:print('正在等待显存释放，最多 12 秒…',file=sys.stderr,flush=True)
        sleep(1)

def is_oom20(detail):
    t=str(detail).lower()
    return any(s in t for s in ('out of memory','cuda oom','cuda_error_out_of_memory','cudaerroroutofmemory',
             'allocation on device','outofmemoryerror','显存不足','视觉模型需要至少','not enough gpu memory','显存低于'))

def propagate21(exc):
    """A model failure must never be downgraded to missing visual evidence."""
    if isinstance(exc,(InterruptedError,MemoryError)) or is_oom20(exc):
        raise exc

def probe20():
    home,code=paths20()
    lines=['Python '+platform.python_version()+'    '+sys.executable]
    result={'total':0,'free':0,'gpu':''}
    for name in ('PIL','numpy','cv2','onnxruntime'):
        lines.append(name+('  可用' if importlib.util.find_spec(name) else '  未发现'))
    try:
        import torch
        lines.append('PyTorch '+str(torch.__version__)+'    CUDA '+str(getattr(torch.version,'cuda',None) or '不可用'))
        if torch.cuda.is_available():
            free,total=(int(n)//(1024**2) for n in torch.cuda.mem_get_info())
            result.update(total=total,free=free,gpu=torch.cuda.get_device_name())
            lines.append('%s    当前可用 %d / %d MiB'%(result['gpu'],free,total))
            lines.append('达到视觉模型的显存预检门槛，不保证实际推理通过。' if free>=5700 else '可用显存低于 5700 MiB，建议先释放绘图模型。')
        else:lines.append('当前 Python 未检测到可用 CUDA，建议检查是否选中了 ComfyUI 的 Python。')
    except Exception as exc:lines.append('PyTorch 检测失败  '+str(exc)[:220])
    for label,paths in [('ComfyUI',[code/'main.py']),('WAI v170',[home/'models/checkpoints/waiIllustriousSDXL_v170.safetensors']),
       ('Qwen3-VL',[home/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors']),
       ('KREA2 Turbo',[home/'models'/v/'krea2_turbo_fp8_scaled.safetensors' for v in ('diffusion_models','unet')]),
       ('KREA2 VAE',[home/'models/vae/qwen_image_vae.safetensors'])]:
        lines.append(label+('  已找到' if any(p.is_file() for p in paths) else '  默认路径未找到'))
    result['report']='\r\n'.join(lines)
    return result

if __name__=='__main__' and sys.argv[1:]==['--probe']:
    print(json.dumps(probe20(),ensure_ascii=False))

if __name__=='__main__' and sys.argv[1:2]==['--serve22']:
    import runpy
    offline22()
    server=paths20()[1].resolve()/'main.py'
    sys.path.insert(0,str(server.parent))
    sys.argv=[str(server)]+sys.argv[2:]
    runpy.run_path(str(server),run_name='__main__')


def choose49(free,total):
    if not 0<=free<=total or total<1024:return 'unknown'
    if free<2048:return 'busy'
    if total<11300 or free<9700:return 'compact'
    return 'standard'

def owned49(folder,stop,log,probe=None,delay=time.sleep):
    # Only for a newly spawned private service. Never kill, unload or resubmit.
    def read():
        import pynvml as n
        n.nvmlInit()
        try:
            if n.nvmlDeviceGetCount()!=1:return (0,0)
            mem=n.nvmlDeviceGetMemoryInfo(n.nvmlDeviceGetHandleByIndex(0))
            return mem.free//1048576,mem.total//1048576
        finally:n.nvmlShutdown()
    for tick in range(13):
        stop()
        try:free,total=(probe or read)()
        except Exception:return 'unknown'
        status=choose49(free,total)
        if status!='busy':break
        if tick==0:log('显存紧张，等待空闲 · 最多 12 秒，可停止')
        if tick<12:delay(1)
    if status=='busy':raise RuntimeError('显存不足，未提交任务。请释放本机显存后再续跑。')
    if status=='compact' and not low20():log('本次独立服务使用低显存模式，尺寸、种子和采样参数不变')
    if status=='compact':os.environ['HUIJING_PROFILE20']='compact'
    if status!='unknown':
        (folder/'memory49.json').write_text(json.dumps(dict(free_MiB=free,total_MiB=total,compact=low20(),wait=tick)))
    return status

