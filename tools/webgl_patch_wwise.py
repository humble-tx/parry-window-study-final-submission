"""Re-apply the browser-build patches to the reconstructed original scripts (they are not in the repository).
Run from the project root after restoring Assets/Scripts/Assembly-CSharp:
    python tools/webgl_patch_wwise.py
1. AkSoundEnginePINVOKE.cs: every [DllImport("AkSoundEngine")] extern gets a managed no-op stub under UNITY_WEBGL.
2. AkSoundEngine.cs: every PostEvent(string|uint, ...), SeekOnEvent(string, ..int..) and StopPlayingID(...)
   forward to WebAudio under UNITY_WEBGL.
Idempotent: a method that is already patched is left alone."""
import re

base = "Assets/Scripts/Assembly-CSharp/"


def read(p):
    raw = open(p, "rb").read()
    bom = raw[:3] == b"\xef\xbb\xbf"
    s = raw.decode("utf-8-sig")
    crlf = "\r\n" in s
    return s.replace("\r\n", "\n"), bom, crlf


def write(p, s, bom, crlf):
    if crlf:
        s = s.replace("\n", "\r\n")
    open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))


def split_args(a):
    out, d, cur = [], 0, ""
    for ch in a:
        if ch == "[":
            d += 1
        if ch == "]":
            d -= 1
        if ch == "," and d == 0:
            out.append(cur.strip())
            cur = ""
        else:
            cur += ch
    if cur.strip():
        out.append(cur.strip())
    return out


# ---- 1. native imports -> stubs
p = base + "AkSoundEnginePINVOKE.cs"
s, bom, crlf = read(p)
if "UNITY_WEBGL" in s:
    print("PINVOKE already patched")
else:
    pat = re.compile(
        r'(?P<ind>[ \t]*)\[DllImport\("AkSoundEngine"[^\]]*\)\]\n(?P<ret>[ \t]*\[return:[^\n]*\]\n)?[ \t]*'
        r'(?P<mods>(?:public |private |internal |protected )*)static extern (?P<type>[\w\.\[\]<>]+) (?P<name>\w+)\((?P<args>.*?)\);',
        re.S)

    def sub(m):
        ind, typ, name, args = m.group("ind"), m.group("type"), m.group("name"), m.group("args")
        assigns = ""
        for a in split_args(args):
            a2 = re.sub(r"\[[^\]]*\]\s*", "", a).strip()
            mm = re.match(r"out\s+(\S+)\s+(\w+)$", a2)
            if mm:
                assigns += ind + "\t" + mm.group(2) + " = default(" + mm.group(1) + ");\n"
        body = assigns + ("" if typ == "void" else ind + "\treturn default(" + typ + ");\n")
        return ("#if UNITY_WEBGL && !UNITY_EDITOR\n" + ind + m.group("mods") + "static " + typ + " " + name + "(" + args + ")\n" +
                ind + "{\n" + body + ind + "}\n#else\n" + m.group(0) + "\n#endif")

    s2, n = pat.subn(sub, s)
    write(p, s2, bom, crlf)
    print("PINVOKE stubs:", n)

# ---- 2. sound engine entry points -> WebAudio
p = base + "AkSoundEngine.cs"
s, bom, crlf = read(p)
count = 0
out = []
pos = 0
sig = re.compile(r"public static uint PostEvent\((string in_pszEventName|uint in_eventID)[^\n]*\)\n\t\{\n")
for m in sig.finditer(s):
    out.append(s[pos:m.end()])
    pos = m.end()
    if "WebAudio." not in s[m.end():m.end() + 80]:
        arg = "in_pszEventName" if m.group(1).startswith("string") else "in_eventID"
        out.append("#if UNITY_WEBGL && !UNITY_EDITOR\n\t\treturn WebAudio.Post(" + arg + ");\n#endif\n")
        count += 1
out.append(s[pos:])
s = "".join(out)


def ins(signature, text):
    global s
    i = s.index(signature)
    j = s.index("{\n", i) + 2
    if "WebAudio." in s[j:j + 80]:
        return
    s = s[:j] + text + s[j:]


ins("public static AKRESULT SeekOnEvent(string in_pszEventName, GameObject in_gameObjectID, int in_iPosition, bool in_bSeekToNearestMarker, uint in_PlayingID)",
    "#if UNITY_WEBGL && !UNITY_EDITOR\n\t\tWebAudio.Seek(in_PlayingID, in_iPosition);\n\t\treturn AKRESULT.AK_Success;\n#endif\n")
for sg in ["public static void StopPlayingID(uint in_playingID, int in_uTransitionDuration, AkCurveInterpolation in_eFadeCurve)",
           "public static void StopPlayingID(uint in_playingID, int in_uTransitionDuration)",
           "public static void StopPlayingID(uint in_playingID)"]:
    ins(sg, "#if UNITY_WEBGL && !UNITY_EDITOR\n\t\tWebAudio.Stop(in_playingID);\n\t\treturn;\n#endif\n")
write(p, s, bom, crlf)
print("AkSoundEngine: PostEvent overloads newly hooked:", count)
