#!/usr/bin/env python3
"""Looks through folders and zip files for anything personal before they are packed or published.

    python -I tools/pii_check.py [--patterns FILE] [--open-all] FOLDER_OR_ZIP ...

Prints one line per hit, `file:line: kind: what` (binary files say `file:@offset`), with the hit masked, and exits
1 when anything was found, 0 when clean, 2 when it could not run. Standard library only.

What it looks at:
  names          every name, user name, e-mail, PC name, address or private link in the patterns file, in text (whole
                 words) and in programs (ASCII and UTF-16, whole words)
  user paths     C:\\Users\\<somebody>, /home/<somebody>, /Users/<somebody>, in text and in programs
  addresses      IPv4 addresses that are not version numbers, MAC addresses, LAN host names (DESKTOP-xxxxxxx)
  logins         GitHub, AWS and Slack tokens, private keys, signed tokens, Discord web hooks, Steam ids,
                 `token = ...`, `password = ...`, `client_id = ...` and such with a value
  private links  Google Docs and Drive, Dropbox, OneDrive, WeTransfer, Discord invitations, UNC paths, localhost
  run files      logs, saves, progress (.data, vise.storage), backups, crash dumps, Spotify data, Kerosene state,
                 locks, pids, .lnk, desktop.ini, Thumbs.db: files that belong to a game that was played, not to an
                 install. These are named and never opened.
  settings       absolute paths of this PC in settings files, scripts and texts
  metadata       zip comments and unix owners, PNG text chunks, JPEG Exif, PE version strings and .pdb paths

The patterns file (default: pii_patterns.txt beside this script, or $PII_PATTERNS) is private and never published.
One pattern a line, `kind: text`; a line without a kind is a name. Kinds: name, user, email, host, ip, mac, id,
link, path. `allow: REGEX` lines name false alarms that are left out (matched against `path:line: kind: what`).
A hit is never printed in full: `A****` for a word, `a***@e***` for an e-mail, `<user>` for a user folder.
"""
import io
import os
import re
import struct
import sys
import zipfile

# ---- what counts, without any private pattern ----

# files that belong to a run of the game, a backup, or a login, by name (lower case, matched against the path inside the
# folder or zip, with forward slashes)
RUN_FILES = [
    (r"(^|/)\.data(/|$)", "progress folder (.data)"),
    (r"(^|/)vise\.storage[^/]*$", "progress (vise.storage)"),
    (r"\.log(\.[0-9]+)?$", "log"),
    (r"(^|/)[^/]*\.(bak|old|orig|dmp|mdmp|tmp|pid|lock)$", "backup, dump or lock file"),
    (r"(^|/)[^/]*\.before-[^/]*$", "backup copy"),
    (r"(^|/)[^/]*_original\.(dll|asi|exe)$", "the game's kept file (a run, not an install)"),
    (r"(^|/)[^/]*crash[^/]*\.txt$", "crash text"),
    (r"(^|/)my-bug-report[^/]*\.txt$", "bug report"),
    (r"(^|/)(backup|_backups|backups|logs|saves|save)(/|$)", "backup, log or save folder"),
    (r"(^|/)[^/]*\.(sav|save|sgd|dat)$", "save file"),
    (r"(^|/)soloist(/|$)", "Spotify data (soloist)"),
    (r"(^|/)library\.json$", "Spotify library"),
    (r"(^|/)client_id[^/]*$", "Spotify client id"),
    (r"(^|/)plugins/spotify_radio(/|$)", "Spotify plugin data"),
    (r"(^|/)[^/]*(token|cookie|credential|secret)[^/]*$", "login file"),
    (r"(^|/)[^/]*session[^/]*\.json$", "session file"),
    (r"(^|/)(auth|api_key|apikey|device_id)[^/]*$", "login file"),
    (r"(^|/)kerosene/(restore_point|state|sandbox_state|settings)\.ini$", "Kerosene state (a run)"),
    (r"(^|/)modmee_(character|saved)[^/]*", "Modmee saved characters (a run)"),
    (r"(^|/)homestead-[^/]*$", "Homestead progress"),
    (r"(^|/)truekeys-run[^/]*$", "Truekeys run file"),
    (r"(^|/)installed\.txt$", "install record (a run)"),
    (r"(^|/)vicetrace\.log$", "trace log"),
    (r"(^|/)[^/]*\.lnk$", "Windows shortcut (holds the PC's paths and name)"),
    (r"(^|/)desktop\.ini$", "desktop.ini"),
    (r"(^|/)thumbs\.db$", "Thumbs.db"),
    (r"(^|/)__macosx(/|$)", "macOS resource fork"),
    (r"(^|/)\.ds_store$", ".DS_Store"),
    (r"(^|/)\.(git|svn|hg)(/|$)", "repository folder"),
]
RUN_FILES = [(re.compile(p, re.I), what) for p, what in RUN_FILES]

# never opened unless --open-all: the rule for helpers on this PC (test/AGENTS.md)
NOT_OPENED = {"vise-vfs.asi", "homestead.exe"}

SETTINGS_EXT = (".ini", ".json", ".toml", ".cfg", ".conf", ".xml", ".yaml", ".yml", ".txt", ".md", ".env", ".properties",
                ".bat", ".cmd", ".ps1", ".sh", ".py", ".lua", ".luau", ".cs", ".rs", ".c", ".cpp", ".h", ".js", ".ts", ".html", ".csv", ".tsv")

# (kind, regex on text, words of which one must be in the lower-cased text first: saves time on big files)
SECRETS = [
    ("GitHub token", r"\b(gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,})", ("ghp_", "gho_", "ghu_", "ghs_", "ghr_", "github_pat_")),
    ("AWS key", r"\bAKIA[0-9A-Z]{16}\b", ("akia",)),
    ("Slack token", r"\bxox[abprs]-[A-Za-z0-9-]{10,}", ("xox",)),
    ("private key", r"-----BEGIN (RSA |EC |OPENSSH |DSA |ENCRYPTED |PGP )?PRIVATE KEY( BLOCK)?-----", ("private key",)),
    ("signed token", r"\beyJ[A-Za-z0-9_\-]{15,}\.[A-Za-z0-9_\-]{15,}\.[A-Za-z0-9_\-]{10,}", ("eyj",)),
    ("Discord web hook", r"(?i)discord(app)?\.com/api/webhooks/\d+/[A-Za-z0-9_\-]+", ("webhooks",)),
    ("Spotify cookie", r"\bsp_dc\s*[:=]\s*[\"']?[A-Za-z0-9_\-]{20,}", ("sp_dc",)),
    ("Steam id", r"(?<![0-9])7656119[0-9]{10}(?![0-9])|\bSTEAM_[0-5]:[01]:[0-9]{4,}\b|\[U:1:[0-9]{4,}\]", ("7656119", "steam_", "[u:1:")),
    ("login value",
     r"(?i)\b((refresh|access|auth|session|bearer|id|client|api|user)[_\- ]?token|token|client[_\- ]?(id|secret)|api[_\- ]?key|passw(or)?d|passwd|secret|webhook)"
     r"[\"']?\s*[:=]\s*[\"']?(?=[^\s\"']*\d)[A-Za-z0-9_\-\./+=~]{16,}", ("token", "client", "api", "passw", "secret", "webhook")),
    ("bearer", r"(?i)\bbearer\s+(?=[^\s\"']*\d)[A-Za-z0-9_\-\./+=~]{16,}", ("bearer",)),
    ("short password", r"(?im)^\s*[\"']?(\w*password|passwd|pwd|\w*secret)[\"']?\s*[:=]\s*[\"']?(?![\"'\s,;]|none|null|false|true|0\b|\$|%|<|\{)[^\s\"',;]{4,}", ("passw", "pwd", "secret")),
]
SECRETS = [(k, re.compile(p), w) for k, p, w in SECRETS]

PRIVATE_LINKS = re.compile(
    r"(?i)\b(docs\.google\.com/(spreadsheets|document|presentation|forms)/[^\s\"'<>)]+"
    r"|drive\.google\.com/[^\s\"'<>)]+|dropbox\.com/(s|sh|scl)/[^\s\"'<>)]+|1drv\.ms/[^\s\"'<>)]+|onedrive\.live\.com/[^\s\"'<>)]+"
    r"|we\.tl/[^\s\"'<>)]+|wetransfer\.com/downloads/[^\s\"'<>)]+|discord\.gg/[^\s\"'<>)]+|discord\.com/invite/[^\s\"'<>)]+"
    r"|pastebin\.com/[^\s\"'<>)]+|mailto:[^\s\"'<>)]+)")
UNC_PATH = re.compile(r"(?<![\\\w])\\\\[A-Za-z0-9_.\-]{2,}\\[A-Za-z0-9_.$\-]+")
# a user folder: C:\Users\x, \Users\x, /c/Users/x, /Users/x (macOS), /home/x. Not "/users/me" in a web address.
USER_PATH = re.compile(r"(?i)(?:[a-z]:[\\/]+|(?<![a-z0-9/:.])[\\/])users[\\/]+([^\\/\s\"'<>|:*?]+)|/home/([a-z0-9_][a-z0-9_\-]{1,30})(?![a-z0-9_\-])|/c/Users/([^/\s\"']+)")
USER_PATH_BYTES = re.compile(rb"(?i)(?:[a-z]:[\\/]+|(?<![a-z0-9/:.])\\)users[\\/]+([^\\/\x00-\x20\"'<>|:*?]{1,64})")
USER_PATH_WIDE = re.compile(rb"(?i)(?:[a-z]\x00:\x00[\\/]\x00|\\\x00)u\x00s\x00e\x00r\x00s\x00[\\/]\x00((?:[^\\/\x00\"'<>|:*?]\x00){1,64})")
ABS_PATH = re.compile(r"(?<![A-Za-z0-9])([A-Za-z]:\\+(?!Windows\\|Program Files)[^\s\"'<>|*?;,)]{1,80})")
IPV4 = re.compile(r"(?<![\w.\-])((?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(?:\.(?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)){3})(?![\w.\-])")
VERSION_WORDS = re.compile(r"(?i)(version|build|v\.?\s*$|release|vodka|vise|game|\.0\.|[0-9]\.[0-9]\.[0-9]\.[0-9])")
MAC = re.compile(r"(?<![0-9A-Fa-f:\-])([0-9A-Fa-f]{2}(?:[:-])[0-9A-Fa-f]{2}(?:(?:[:-])[0-9A-Fa-f]{2}){4})(?![0-9A-Fa-f:\-])")
LAN_HOST = re.compile(r"\b((?:DESKTOP|LAPTOP|WIN|PC|MSEDGEWIN10|DESKTOP)-[A-Z0-9]{5,10})\b")
PDB_PATH = re.compile(rb"[A-Za-z]:\\[\x20-\x7e]{3,250}?\.pdb")
EMAIL = re.compile(r"(?i)\b([a-z0-9._%+\-]+)@([a-z0-9.\-]+\.[a-z]{2,})\b")
# in a program: two letters at least on each side, a lower-case ending: random bytes make `j@N.jB`, nobody's address
EMAIL_BYTES = re.compile(rb"\b([a-zA-Z0-9._%+\-]{2,64})@([a-zA-Z0-9\-]{2,63}(?:\.[a-zA-Z0-9\-]{1,63})*\.[a-z]{2,10})\b")
WORD_PARTS = re.compile(r"[a-z0-9]+")


def masked_word(w):
    w = str(w)
    if not w:
        return "?"
    return w[0] + "*" * (len(w) - 1)


def masked_email(user, domain):
    return masked_word(user) + "@" + masked_word(domain.split(".")[0]) + "." + ".".join(domain.split(".")[1:])


def mask_user_paths(s):
    """C:\\Users\\somebody\\x becomes C:\\Users\\<user>\\x; the same for /home/ and /c/Users/."""
    def one(m):
        gi = m.lastindex
        if not gi:
            return m.group(0)
        return m.group(0)[: m.start(gi) - m.start(0)] + "<user>" + m.group(0)[m.end(gi) - m.start(0):]
    return USER_PATH.sub(one, s)


class Patterns:
    """The private patterns: literal words, matched as whole words, case blind, in text and in programs."""

    def __init__(self, path):
        self.items = []          # (kind, lower word)
        self.allow = []          # compiled regexes
        with open(path, encoding="utf-8-sig") as f:
            for n, line in enumerate(f, 1):
                line = line.strip()
                if not line or line.startswith("#"):
                    continue
                kind, _, text = line.partition(":")
                if _ and kind.strip().lower() in ("name", "user", "email", "host", "ip", "mac", "id", "link", "path", "allow"):
                    kind = kind.strip().lower()
                    text = text.strip()
                else:
                    kind, text = "name", line
                if kind == "allow":
                    self.allow.append(re.compile(text))
                    continue
                if len(text) < 3:
                    raise SystemExit("pii_patterns.txt line %d: a pattern needs at least 3 characters" % n)
                self.items.append((kind, text.lower()))
        if not self.items:
            raise SystemExit("the patterns file holds no pattern")
        # whole words: not glued to a letter or digit on either side (a car named "...name..." is not a hit)
        self.words = [w for _, w in sorted(self.items, key=lambda i: -len(i[1]))]
        self.text_re = re.compile(r"(?<![a-z0-9])(" + "|".join(re.escape(w) for w in self.words) + r")(?![a-z0-9])", re.I)
        self.word_bytes = [(w, w.encode("latin-1", "replace"), w.encode("utf-16-le")) for w in self.words]
        self.cache = {}
        # a word listed twice (a user name that is also in the names list) keeps its more telling kind
        self.kind_of = {w: k for k, w in sorted(self.items, key=lambda i: i[0] == "name", reverse=True)}
        self.user_folders = {w for k, w in self.items if k == "user"}

    def kind(self, word):
        return self.kind_of.get(word.lower(), "name")

    def bytes_re_of(self, low):
        """A whole-word regex over the words that are in these (lower-cased) bytes at all, or None."""
        present = tuple(w for w, plain, _ in self.word_bytes if plain in low)
        if not present:
            return None
        key = ("plain", present)
        if key not in self.cache:
            alts = b"|".join(re.escape(w.encode("latin-1", "replace")) for w in present)
            self.cache[key] = re.compile(rb"(?<![a-z0-9])(" + alts + rb")(?![a-z0-9])", re.I)
        return self.cache[key]

    def wide_re_of(self, low):
        present = tuple(w for w, _, wide in self.word_bytes if wide in low)
        if not present:
            return None
        key = ("wide", present)
        if key not in self.cache:
            alts = b"|".join(re.escape(w.encode("utf-16-le")) for w in present)
            self.cache[key] = re.compile(rb"(?<![a-z0-9]\x00)(" + alts + rb")(?![a-z0-9]\x00)", re.I)
        return self.cache[key]

    def allowed(self, line):
        return any(a.search(line) for a in self.allow)


class Report:
    def __init__(self, patterns):
        self.p = patterns
        self.lines = []
        self.seen = set()
        self.files = 0
        self.notes = []

    def hit(self, where, line, kind, what):
        where = mask_user_paths(where)                  # the scanned folder may lie under C:\Users\<user> itself
        for w in self.p.user_folders:
            where = re.sub(r"(?i)(?<![a-z0-9])" + re.escape(w) + r"(?![a-z0-9])", "<user>", where)
        text = "%s:%s: %s: %s" % (where, line, kind, what)
        if text in self.seen or self.p.allowed(text):
            return
        self.seen.add(text)
        self.lines.append(text)

    def mask_path(self, s):
        """A path with the user folder taken out, cut short."""
        s = mask_user_paths(s)
        for w in self.p.user_folders:
            s = re.sub(r"(?i)(?<![a-z0-9])" + re.escape(w) + r"(?![a-z0-9])", "<user>", s)
        s = self.p.text_re.sub(lambda m: masked_word(m.group(0)), s)
        return s[:60] + ("..." if len(s) > 60 else "")


# ---- text ----

def scan_text(rep, where, text, ext):
    # Every pattern runs once over the whole text (a loop over the lines is twenty times slower on big files);
    # the line of a hit comes from the position of the line breaks.
    import bisect
    low = text.lower()
    breaks = [m.start() for m in re.finditer("\n", text)]

    def line_of(pos):
        return bisect.bisect_right(breaks, pos - 1) + 1 if pos else 1

    for m in rep.p.text_re.finditer(text):
        w = m.group(1)
        k = rep.p.kind(w)
        rep.hit(where, line_of(m.start()), k, ("<user>" if k == "user" else masked_word(w)) + " (%d chars)" % len(w))
    if "@" in text:
        for m in EMAIL.finditer(text):
            if m.group(2).lower().endswith((".example", "example.com", "example.org")) or m.group(0).lower() in rep.p.kind_of:
                continue                # listed e-mails are reported above, by their kind
            rep.hit(where, line_of(m.start()), "email", masked_email(m.group(1), m.group(2)))
    if "users" in low or "/home/" in low:
        for m in USER_PATH.finditer(text):
            rep.hit(where, line_of(m.start()), "user path", mask_user_paths(m.group(0)))
    if any(w in low for w in ("google.com", "dropbox", "1drv", "onedrive", "we.tl", "wetransfer", "discord", "pastebin", "mailto:")):
        for m in PRIVATE_LINKS.finditer(text):
            rep.hit(where, line_of(m.start()), "private link", rep.mask_path(m.group(0).split("/")[0]) + "/...")
    if "\\\\" in text:
        for m in UNC_PATH.finditer(text):
            rep.hit(where, line_of(m.start()), "network path", masked_word(m.group(0)[2:].split("\\")[0]))
    for m in IPV4.finditer(text):
        ip = m.group(1)
        parts = [int(x) for x in ip.split(".")]
        if max(parts) < 10 or parts[0] == 127 or ip in ("0.0.0.0", "255.255.255.255", "255.255.255.0"):
            continue             # 1.0.2.1 is a version, 8.8.8.8 is nobody's, 127.x is this PC talking to itself
        before = text[max(0, m.start() - 16): m.start()].rsplit("\n", 1)[-1]
        if VERSION_WORDS.search(before):
            continue
        rep.hit(where, line_of(m.start()), "ip address", ip.split(".")[0] + ".*.*.*")
    for m in MAC.finditer(text):
        rep.hit(where, line_of(m.start()), "mac address", m.group(1)[:5] + ":**:**:**:**")
    for m in LAN_HOST.finditer(text):
        rep.hit(where, line_of(m.start()), "pc name", masked_word(m.group(1)))
    for kind, rx, words in SECRETS:
        if not any(w in low for w in words):
            continue
        for m in rx.finditer(text):
            what = "-----BEGIN ... PRIVATE KEY-----" if kind == "private key" else masked_word(m.group(0).strip()[:12])
            rep.hit(where, line_of(m.start()), "login: " + kind, what)
    if ext in SETTINGS_EXT and ":\\" in text:
        for m in ABS_PATH.finditer(text):
            rep.hit(where, line_of(m.start()), "absolute path", rep.mask_path(m.group(1)))


# ---- programs and other binary files ----

def scan_bytes(rep, where, data, offset=0):
    # A regex over many megabytes of a program is slow; a plain `in` is fast. So every pattern is only run when its
    # letters are in the file at all.
    low = data.lower()
    for word_re, wide in ((rep.p.bytes_re_of(low), False), (rep.p.wide_re_of(low), True)):
        if word_re is None:
            continue
        for m in word_re.finditer(data):
            w = m.group(1).decode("utf-16-le" if wide else "latin-1", "replace")
            k = rep.p.kind(w)
            rep.hit(where, "@0x%x" % (offset + m.start()), k + (" in a program (UTF-16)" if wide else " in a program"), ("<user>" if k == "user" else masked_word(w)))
    if b"users" in low:
        for m in USER_PATH_BYTES.finditer(data):
            rep.hit(where, "@0x%x" % (offset + m.start()), "user path in a program", "Users\\<user>")
    if b"u\x00s\x00e\x00r\x00s\x00" in low:
        for m in USER_PATH_WIDE.finditer(data):
            rep.hit(where, "@0x%x" % (offset + m.start()), "user path in a program (UTF-16)", "Users\\<user>")
    if b".pdb" in low:
        for m in PDB_PATH.finditer(data):
            rep.hit(where, "@0x%x" % (offset + m.start()), "pdb path", rep.mask_path(m.group(0).decode("latin-1")))
    if b"@" in data:
        for m in EMAIL_BYTES.finditer(data):
            dom = m.group(2).decode("latin-1")
            if dom.lower().endswith((".example", "example.com", "example.org")) or dom.lower() in ("w3.org", "openxmlformats.org", "schemas.microsoft.com"):
                continue
            if m.group(0).decode("latin-1").lower() in rep.p.kind_of:
                continue
            rep.hit(where, "@0x%x" % (offset + m.start()), "email in a program", masked_email(m.group(1).decode("latin-1"), dom))
    text = None
    for kind, rx, words in SECRETS[:8]:
        if not any(w.encode() in low for w in words):
            continue
        if text is None:
            text = data.decode("latin-1")
        for m in rx.finditer(text):
            rep.hit(where, "@0x%x" % (offset + m.start()), "login: " + kind, masked_word(m.group(0).strip()[:12]))


def pe_version_strings(data):
    i = data.find("VS_VERSION_INFO".encode("utf-16-le"))
    if i < 0:
        return []
    seg = data[i: i + 8192]
    return [s.decode("utf-16-le") for s in re.findall(rb"(?:[\x20-\x7e]\x00){3,}", seg)]


def scan_pe(rep, where, data):
    strings = pe_version_strings(data)
    for s in strings:
        for m in rep.p.text_re.finditer(s):
            w = m.group(1)
            rep.hit(where, "@version", rep.p.kind(w) + " in the version strings", masked_word(w))
        for m in USER_PATH.finditer(s):
            rep.hit(where, "@version", "user path in the version strings", rep.mask_path(s))
        for m in EMAIL.finditer(s):
            rep.hit(where, "@version", "email in the version strings", masked_email(m.group(1), m.group(2)))


def png_chunks(data):
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        return
    at = 8
    while at + 8 <= len(data):
        n, typ = struct.unpack(">I4s", data[at: at + 8])
        body = data[at + 8: at + 8 + n]
        yield typ.decode("latin-1"), body
        at += 12 + n
        if typ == b"IEND":
            return


def scan_png(rep, where, data):
    for typ, body in png_chunks(data):
        if typ in ("tEXt", "zTXt", "iTXt"):
            key = body.split(b"\x00", 1)[0].decode("latin-1", "replace")
            rest = body.split(b"\x00", 1)[1] if b"\x00" in body else b""
            if typ == "zTXt" and len(rest) > 1:
                try:
                    import zlib
                    rest = zlib.decompress(rest[1:])
                except Exception:
                    rest = b"(compressed)"
            if typ == "iTXt":
                parts = rest.split(b"\x00", 3)
                rest = parts[3] if len(parts) == 4 else rest
            val = rest.decode("utf-8", "replace")
            rep.hit(where, "@png", "picture text chunk", "%s %s = %s" % (typ, key, rep.mask_path(val.replace("\n", " ")[:40])))
        elif typ == "eXIf":
            rep.hit(where, "@png", "picture Exif", "%d bytes" % len(body))


def scan_jpeg(rep, where, data):
    if data[:2] != b"\xff\xd8":
        return
    at = 2
    while at + 4 <= len(data) and data[at] == 0xFF:
        marker, n = data[at + 1], struct.unpack(">H", data[at + 2: at + 4])[0]
        if marker in (0xE1, 0xED, 0xFE):
            body = data[at + 4: at + 2 + n]
            what = {0xE1: "Exif or XMP", 0xED: "Photoshop IPTC", 0xFE: "comment"}[marker]
            words = re.findall(rb"[\x20-\x7e]{4,}", body[:4000])
            shown = " ".join(w.decode("latin-1") for w in words[:6])[:60]
            rep.hit(where, "@jpeg", "picture " + what, rep.mask_path(shown) or ("%d bytes" % len(body)))
        if marker == 0xDA:
            break
        at += 2 + n


# ---- files, folders, zips ----

def kind_of_text(data):
    """The text of a file, or None when it is a program or a picture."""
    if data[:2] in (b"\xff\xfe", b"\xfe\xff"):
        try:
            return data.decode("utf-16")
        except UnicodeDecodeError:
            return None
    head = data[:65536]
    if b"\x00" in head:
        return None
    try:
        return data.decode("utf-8-sig")
    except UnicodeDecodeError:
        try:
            head.decode("utf-8")        # a text that only goes wrong later: latin-1 it is
            return data.decode("latin-1")
        except UnicodeDecodeError:
            bad = sum(1 for b in head if b < 9 or 13 < b < 32)
            return data.decode("latin-1") if bad == 0 else None


def scan_name(rep, where, inner, open_all):
    """Hits on the name alone. True when the file must not be opened."""
    low = inner.lower()
    base = low.rsplit("/", 1)[-1]
    for m in rep.p.text_re.finditer(inner):
        w = m.group(1)
        k = rep.p.kind(w)
        rep.hit(where, 0, k + " in a file name", "<user>" if k == "user" else masked_word(w))
    for rx, what in RUN_FILES:
        if rx.search(low):
            rep.hit(where, 0, "run file", what + " (not opened)")
            return True
    if base in NOT_OPENED and not open_all:
        rep.notes.append(where + ": not opened (the rule for helpers on this PC); --open-all opens it")
        return True
    return False


def scan_data(rep, where, inner, data):
    rep.files += 1
    ext = os.path.splitext(inner.lower())[1]
    text = None if ext in (".png", ".jpg", ".jpeg", ".gif", ".wav", ".ogg", ".mp3", ".dll", ".asi", ".exe", ".zip", ".rpf", ".zcd") else kind_of_text(data)
    if text is not None:
        scan_text(rep, where, text, ext)
        return
    if data[:2] == b"MZ":
        scan_pe(rep, where, data)
    elif data[:8] == b"\x89PNG\r\n\x1a\n":
        scan_png(rep, where, data)
    elif data[:2] == b"\xff\xd8":
        scan_jpeg(rep, where, data)
    step, overlap = 8 << 20, 4096
    at = 0
    while at < len(data) or at == 0:
        scan_bytes(rep, where, data[at: at + step + overlap], at)
        at += step
        if at >= len(data):
            break


def read_file(path):
    with open(path, "rb") as f:
        return f.read()             # not read(n) with a big n: that asks for the whole n up front, a second a file


def scan_zip(rep, where, data_or_path, open_all):
    try:
        z = zipfile.ZipFile(io.BytesIO(data_or_path) if isinstance(data_or_path, bytes) else data_or_path)
    except zipfile.BadZipFile as e:
        rep.hit(where, 0, "zip", "cannot be read: %s" % e)
        return
    with z:
        if z.comment:
            rep.hit(where, "@zip", "zip comment", rep.mask_path(z.comment.decode("utf-8", "replace")[:60]))
        for inf in z.infolist():
            entry = where + "!/" + inf.filename
            if inf.comment:
                rep.hit(entry, "@zip", "zip entry comment", rep.mask_path(inf.comment.decode("utf-8", "replace")[:60]))
            extra = inf.extra
            while len(extra) >= 4:
                eid, n = struct.unpack("<HH", extra[:4])
                if eid in (0x7875, 0x5855):
                    rep.hit(entry, "@zip", "zip unix owner", "uid/gid of the packing PC (extra field 0x%04x)" % eid)
                extra = extra[4 + n:]
            if inf.is_dir():
                scan_name(rep, entry, inf.filename.rstrip("/") + "/", open_all)
                continue
            if scan_name(rep, entry, inf.filename, open_all):
                continue
            if inf.filename.lower().endswith(".zip"):
                scan_zip(rep, entry, z.read(inf), open_all)
            else:
                scan_data(rep, entry, inf.filename, z.read(inf))


def scan_folder(rep, root, open_all):
    root = os.path.abspath(root)
    for here, dirs, files in os.walk(root):
        dirs.sort()
        rel_here = os.path.relpath(here, root).replace("\\", "/")
        for d in list(dirs):
            inner = (d if rel_here == "." else rel_here + "/" + d) + "/"
            if scan_name(rep, os.path.join(here, d), inner, open_all):
                dirs.remove(d)                      # a .data or saves folder: named once, never opened
        for fn in sorted(files):
            path = os.path.join(here, fn)
            inner = fn if rel_here == "." else rel_here + "/" + fn
            if os.path.islink(path):
                rep.hit(path, 0, "link", "a symbolic link (not followed)")
                continue
            if scan_name(rep, path, inner, open_all):
                continue
            if fn.lower().endswith(".zip"):
                scan_zip(rep, path, path, open_all)
            else:
                scan_data(rep, path, inner, read_file(path))


def find_patterns(arg):
    if arg:
        return arg if os.path.isfile(arg) else None
    for p in (os.environ.get("PII_PATTERNS"), os.path.join(os.path.dirname(os.path.abspath(__file__)), "pii_patterns.txt")):
        if p and os.path.isfile(p):
            return p
    return None


def main(argv):
    args, patterns, open_all = [], None, False
    it = iter(argv)
    for a in it:
        if a == "--patterns":
            patterns = next(it, None)
        elif a == "--open-all":
            open_all = True
        elif a in ("-h", "--help"):
            print(__doc__)
            return 0
        else:
            args.append(a)
    if not args:
        print(__doc__)
        return 2
    pf = find_patterns(patterns)
    if not pf:
        print("No patterns file. Give --patterns FILE, set PII_PATTERNS, or put pii_patterns.txt beside this script (it is never published).")
        return 2
    rep = Report(Patterns(pf))
    for a in args:
        if os.path.isdir(a):
            scan_folder(rep, a, open_all)
        elif os.path.isfile(a) and a.lower().endswith(".zip"):
            scan_name(rep, a, os.path.basename(a), open_all)
            scan_zip(rep, a, a, open_all)
        elif os.path.isfile(a):
            if not scan_name(rep, a, os.path.basename(a), open_all):
                scan_data(rep, a, os.path.basename(a), read_file(a))
        else:
            print("Not found: " + a)
            return 2
    for line in rep.lines:
        print(line)
    for n in rep.notes:
        print("note: " + n)
    print("%d hit(s) in %d file(s) looked at; %s" % (len(rep.lines), rep.files, "NOT CLEAN" if rep.lines else "clean"))
    return 1 if rep.lines else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
