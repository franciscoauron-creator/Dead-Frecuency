# Lectura (wav, mp3, ogg) y escritura (wav 16 bits) con la libsndfile que ya había en stt_venv, sin instalar nada.
import ctypes as C, glob, os, wave, numpy as np
_d = glob.glob(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'stt_venv', 'Lib', 'site-packages', '_soundfile_data', '*x64.dll'))[0]
_l = C.CDLL(os.path.abspath(_d))
class I(C.Structure): _fields_ = [('frames', C.c_int64), ('sr', C.c_int), ('ch', C.c_int), ('fmt', C.c_int), ('sec', C.c_int), ('seek', C.c_int)]
_l.sf_wchar_open.restype = C.c_void_p; _l.sf_wchar_open.argtypes = [C.c_wchar_p, C.c_int, C.POINTER(I)]
_l.sf_readf_float.restype = C.c_int64; _l.sf_readf_float.argtypes = [C.c_void_p, C.c_void_p, C.c_int64]; _l.sf_close.argtypes = [C.c_void_p]
def leer(f):
    i = I(); h = _l.sf_wchar_open(os.path.abspath(f), 0x10, C.byref(i))
    if not h: raise IOError(f)
    a = np.zeros((i.frames, i.ch), np.float32); n = _l.sf_readf_float(h, a.ctypes.data, i.frames); _l.sf_close(h); return a[:n], i.sr
def escribir(f, x, sr=44100):
    x = np.asarray(x); x = x[:, None] if x.ndim == 1 else x
    with wave.open(f, 'wb') as w:
        w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).round().astype('<i2').tobytes())
