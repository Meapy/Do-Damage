"""Pictures of a scripted run of the Rust client (Windows).

    python tools/testclient/film.py <out prefix> <seconds,seconds,...> <client flags...>

Runs client-rs/target/debug/betterskillys.exe from here with those flags, saves its own window (found by its process id)
as <prefix>_<seconds>.png at each time, counted from its first chat line in a world, then closes
it. The window goes behind the others at the first picture, out of the way. Its log goes to <prefix>.log. The client uses this PC's own options (Music off there means none
here): set CLIENT_APPDATA to a folder with its own betterSkillys-rs/settings.txt to test with others."""
import ctypes, subprocess, sys, time, os
from ctypes import wintypes
from PIL import Image
u, g = ctypes.windll.user32, ctypes.windll.gdi32
try: ctypes.windll.shcore.SetProcessDpiAwareness(2)
except Exception: pass
for f in (u.GetWindowDC, u.GetDC, g.CreateCompatibleDC, g.CreateCompatibleBitmap, g.SelectObject): f.restype = ctypes.c_void_p
g.CreateCompatibleDC.argtypes=[ctypes.c_void_p]; g.CreateCompatibleBitmap.argtypes=[ctypes.c_void_p,ctypes.c_int,ctypes.c_int]
g.SelectObject.argtypes=[ctypes.c_void_p]*2; g.DeleteObject.argtypes=[ctypes.c_void_p]; g.DeleteDC.argtypes=[ctypes.c_void_p]
u.ReleaseDC.argtypes=[ctypes.c_void_p]*2; u.PrintWindow.argtypes=[ctypes.c_void_p,ctypes.c_void_p,ctypes.c_uint]
u.GetDC.argtypes=[ctypes.c_void_p]; u.GetClientRect.argtypes=[ctypes.c_void_p,ctypes.c_void_p]
g.GetDIBits.argtypes=[ctypes.c_void_p,ctypes.c_void_p,ctypes.c_uint,ctypes.c_uint,ctypes.c_void_p,ctypes.c_void_p,ctypes.c_uint]
def window(pid):
    found=[]
    @ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
    def cb(h,_):
        p=wintypes.DWORD(); u.GetWindowThreadProcessId(h,ctypes.byref(p))
        if p.value==pid and u.IsWindowVisible(h): found.append(h)
        return True
    u.EnumWindows(cb,0)
    def area(h):        # the client has an empty helper window too
        r=wintypes.RECT(); u.GetClientRect(h,ctypes.byref(r)); return r.right*r.bottom
    return max(found,key=lambda h:(area(h),u.GetWindowTextLengthW(h))) if found else None
def grab(h,out):
    r=wintypes.RECT(); u.GetClientRect(h,ctypes.byref(r)); w,hh=r.right,r.bottom
    dc=u.GetDC(h); m=g.CreateCompatibleDC(dc); b=g.CreateCompatibleBitmap(dc,w,hh); g.SelectObject(m,b)
    u.PrintWindow(h,m,3)
    hdr=(ctypes.c_char*40)(); import struct
    hdr.raw=struct.pack('<IiiHHIIiiII',40,w,-hh,1,32,0,0,0,0,0,0)
    buf=ctypes.create_string_buffer(w*hh*4); g.GetDIBits(m,b,0,hh,buf,hdr,0)
    Image.frombuffer('RGB',(w,hh),buf,'raw','BGRX',0,1).save(out)
    g.DeleteObject(b); g.DeleteDC(m); u.ReleaseDC(h,dc)
out,times=sys.argv[1],[float(t) for t in sys.argv[2].split(',')]
log=open(out+'.log','w'); env=dict(os.environ,RUST_LOG='info,betterskillys=debug')
if os.environ.get('CLIENT_APPDATA'): env['APPDATA']=os.path.abspath(os.environ['CLIENT_APPDATA'])
p=subprocess.Popen([os.path.abspath('client-rs/target/debug/betterskillys.exe')]+sys.argv[3:],stdout=log,stderr=subprocess.STDOUT,env=env)
try:
    t0=time.time()
    while time.time()-t0<60 and 'game] chat' not in open(out+'.log',errors='ignore').read(): time.sleep(.3)
    if 'game] chat' not in open(out+'.log',errors='ignore').read(): sys.exit('never joined a world: is the world server up?')
    print('joined after %.1f'%(time.time()-t0)); t0=time.time(); behind=False
    for t in times:
        while time.time()-t0<t: time.sleep(.02)
        if p.poll() is not None: print('client ended'); break
        h=window(p.pid)
        if h:
            if u.IsIconic(h): u.ShowWindow(h,4); behind=False; time.sleep(.2)       # shown again, without the focus
            if not behind: u.SetWindowPos(ctypes.c_void_p(h),ctypes.c_void_p(1),0,0,0,0,0x13); behind=True
            grab(h,'%s_%06.2f.png'%(out,t))
finally:
    if p.poll() is None: p.terminate()
