"""tools/pii_check.py: a made-up folder with one file of each kind and one clean file. Everything in here is invented.

    python -I tools/tests/test_pii_check.py
"""
import io
import os
import shutil
import struct
import subprocess
import sys
import tempfile
import unittest
import zipfile
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
TOOL = os.path.join(os.path.dirname(HERE), "pii_check.py")
sys.path.insert(0, os.path.dirname(HERE))
import pii_check  # noqa: E402

# the invented private things; the patterns file in the test names them
USER = "zorbaq"
NAME = "Quintrell"
SURNAME = "Vastermoor"
EMAIL = "quintrell.vastermoor@mailbox-of-nobody.test"
HOST = "DESKTOP-Q7V3ZX1"
LINK = "nobody-at-all/secret-repo"
PATTERNS = "\n".join([
    "# test patterns", "user: " + USER, "name: " + NAME, SURNAME, "email: " + EMAIL, "host: " + HOST, "link: " + LINK,
    "path: F:\\Hidden\\Place", "allow: allowed\\.txt:",
]) + "\n"


def png_with_text(key, value):
    def chunk(typ, body):
        return struct.pack(">I", len(body)) + typ + body + struct.pack(">I", zlib.crc32(typ + body) & 0xFFFFFFFF)
    ihdr = struct.pack(">IIBBBBB", 1, 1, 8, 0, 0, 0, 0)
    idat = zlib.compress(b"\x00\x00")
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"tEXt", key + b"\x00" + value) + chunk(b"IDAT", idat) + chunk(b"IEND", b"")


def jpeg_with_exif(text):
    app1 = b"Exif\x00\x00MM\x00*" + text
    return b"\xff\xd8" + b"\xff\xe1" + struct.pack(">H", len(app1) + 2) + app1 + b"\xff\xda\x00\x02" + b"\xff\xd9"


def fake_pe(version_strings, tail=b""):
    body = b"MZ" + b"\x00" * 62 + b"PE\x00\x00" + b"\x00" * 200
    vs = "VS_VERSION_INFO".encode("utf-16-le") + b"\x00\x00"
    for s in version_strings:
        vs += s.encode("utf-16-le") + b"\x00\x00"
    return body + vs + b"\x00" * 16 + tail


class Made(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.root = tempfile.mkdtemp(prefix="pii-test-")
        cls.pat = os.path.join(cls.root, "patterns.txt")
        with open(cls.pat, "w", encoding="utf-8") as f:
            f.write(PATTERNS)
        cls.folder = os.path.join(cls.root, "pack")
        os.makedirs(os.path.join(cls.folder, "scripts", "lib"))
        os.makedirs(os.path.join(cls.folder, "scripts", ".data"))
        os.makedirs(os.path.join(cls.folder, "plugins", "spotify_radio", "soloist", "data"))
        os.makedirs(os.path.join(cls.folder, "pics"))
        os.makedirs(os.path.join(cls.folder, "bin"))
        os.makedirs(os.path.join(cls.folder, "settings"))
        w = cls.write
        # text kinds
        w("texts/name.txt", "-- changed for %s on Dec 20\n" % NAME)
        w("texts/surname.md", "Thanks to %s for the idea.\n" % SURNAME)
        w("texts/user.luau", "local who = '%s'\n" % USER)
        w("texts/email.txt", "write to %s if it breaks\n" % EMAIL)
        w("texts/userpath.txt", "log at C:\\Users\\%s\\AppData\\Local\\larp\\data\n" % "somebodyelse")
        w("texts/homepath.txt", "built in /home/builder7/src\n")
        w("texts/host.txt", "ran on %s last night\n" % HOST)
        w("texts/lanhost.txt", "\\\\DESKTOP-AB12CD3\\share\\x\n")
        w("texts/ip.txt", "server = 192.168.44.201\n")
        w("texts/mac.txt", "adapter 3C:5A:B4:9F:12:7E\n")
        w("texts/gh.txt", "GITHUB_TOKEN=ghp_" + "a1" * 20 + "\n")        # a file CALLED token would be named, not opened
        w("texts/login.txt", "refresh_token = \"AQB7" + "x9" * 12 + "\"\n")
        w("texts/password.ini", "[spotify]\npassword=hunter2x\n")
        w("texts/steam.txt", "owner 76561198012345678\n")
        w("texts/privatekey.pem", "-----BEGIN RSA PRIVATE KEY-----\nMIIE" + "A" * 40 + "\n-----END RSA PRIVATE KEY-----\n")
        w("texts/link.txt", "sheet: https://docs.google.com/spreadsheets/d/1aBcDeFgHiJk/edit\n")
        w("texts/repolink.txt", "git clone https://github.com/%s.git\n" % LINK)
        w("texts/webhook.txt", "https://discord.com/api/webhooks/123456789/AbCdEf-GhIjKl_12345\n")
        w("settings/paths.ini", "[dirs]\ngame = F:\\Hidden\\Place\\game\nother = D:\\Games\\VODKA\n")
        # run files, named and not opened: their content holds a name that must not be reported a second time
        w("scripts/.data/progress.json", '{"money": 123456, "owner": "%s"}' % NAME)
        w("vise.log", "[INFO] %s started\n" % NAME)
        w("vise.storage.json", "{}")
        w("plugins/spotify_radio/soloist/data/library.json", '{"user": "%s"}' % NAME)
        w("client_id.txt", "abc")
        w("settings/desktop.ini", "[.ShellClassInfo]\n")
        w("pics/Thumbs.db", "x")
        w("Game.lnk", "L\x00\x00\x00")
        w("saves/slot1.sav", "x")
        w("backup/HustleCity/installed.txt", "x")
        w("amd_fidelityfx_loader_xbox_original.dll", "MZ")
        w("texts/%s-notes.txt" % USER, "nothing in here\n")          # the name is in the file's name only
        # metadata
        w("pics/art.png", png_with_text(b"Author", ("C:\\Users\\%s\\art" % USER).encode()), binary=True)
        w("pics/photo.jpg", jpeg_with_exif(("Shot by %s" % NAME).encode()), binary=True)
        w("bin/plugin.asi", fake_pe(["CompanyName", NAME + " Software", "FileVersion", "1.0"]), binary=True)
        w("bin/debug.dll", fake_pe(["FileVersion", "1.0"], tail=("C:\\Users\\%s\\build\\plugin.pdb" % "builder").encode() + b"\x00"), binary=True)
        w("bin/wide.dll", fake_pe(["FileVersion", "1.0"], tail=b"\x00\x00" + ("some text with " + SURNAME + " inside").encode("utf-16-le") + b"\x00\x00"), binary=True)
        w("bin/plain.dll", fake_pe(["FileVersion", "1.0"], tail=b"\x00\x00owner=" + EMAIL.encode() + b"\x00"), binary=True)
        # a car called "ban<user>o" is a word that only holds the user name: no hit
        w("bin/carnames.asi", fake_pe(["FileVersion", "1.0"], tail=b"\x00\x00wym" + USER.encode() + b"car\x00"), binary=True)
        # zip with a comment and a name inside
        buf = io.BytesIO()
        with zipfile.ZipFile(buf, "w") as z:
            z.comment = ("packed by %s" % NAME).encode()
            z.writestr("inside/readme.txt", "hello %s\n" % SURNAME)
            z.writestr("inside/clean.txt", "nothing here\n")
            z.writestr("inside/scripts/.data/state.json", "{}")
        w("parts/part1.zip", buf.getvalue(), binary=True)
        # the clean file, and a false alarm that the allow line leaves out
        w("scripts/lib/hc_clean.luau", "local x = 1 -- a car named wym%scar, version 1.0.2.1, 8.8.8.8 is google\nreturn x\n" % USER)
        w("texts/allowed.txt", "the word %s is fine here\n" % NAME)

    @classmethod
    def write(cls, rel, content, binary=False):
        p = os.path.join(cls.folder, rel.replace("/", os.sep))
        os.makedirs(os.path.dirname(p), exist_ok=True)
        with open(p, "wb" if binary else "w", **({} if binary else {"encoding": "utf-8", "newline": "\n"})) as f:
            f.write(content)

    @classmethod
    def tearDownClass(cls):
        shutil.rmtree(cls.root, ignore_errors=True)

    def run_tool(self, *args, patterns=None):
        # in this process: starting python takes seconds on some PCs, and five runs would make the suite slow
        import contextlib
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            code = pii_check.main(["--patterns", patterns or self.pat] + list(args))
        return code, out.getvalue()

    def hits_for(self, out, rel):
        disk, _, inside = rel.partition("!/")           # paths on disk use the OS separator, paths inside a zip a slash
        rel = disk.replace("/", os.sep) + ("!/" + inside if inside else "")
        return [l for l in out.splitlines() if (os.sep + rel + ":") in l or (os.sep + rel + "!/") in l]

    def test_every_kind_is_found_once_and_the_clean_file_is_not(self):
        code, out = self.run_tool(self.folder)
        self.assertEqual(code, 1, out)
        want = {
            "texts/name.txt": "name", "texts/surname.md": "name", "texts/user.luau": "user", "texts/email.txt": "email",
            "texts/userpath.txt": "user path", "texts/homepath.txt": "user path", "texts/host.txt": "host",
            "texts/lanhost.txt": "network path", "texts/ip.txt": "ip address", "texts/mac.txt": "mac address",
            "texts/gh.txt": "login: GitHub token", "texts/login.txt": "login: login value", "texts/password.ini": "login: short password",
            "texts/steam.txt": "login: Steam id", "texts/privatekey.pem": "login: private key", "texts/link.txt": "private link",
            "texts/repolink.txt": "link", "texts/webhook.txt": "login: Discord web hook", "settings/paths.ini": "absolute path",
            "scripts/.data": "run file", "vise.log": "run file", "vise.storage.json": "run file",
            "plugins/spotify_radio": "run file", "client_id.txt": "run file", "settings/desktop.ini": "run file",
            "pics/Thumbs.db": "run file", "Game.lnk": "run file", "saves": "run file", "backup": "run file",
            "amd_fidelityfx_loader_xbox_original.dll": "run file", "texts/<user>-notes.txt": "user in a file name",    # the path is masked too
            "pics/art.png": "picture text chunk", "pics/photo.jpg": "picture Exif or XMP", "bin/plugin.asi": "name in the version strings",
            "bin/debug.dll": "pdb path", "bin/wide.dll": "name in a program (UTF-16)", "bin/plain.dll": "email in a program",
            "parts/part1.zip": "zip comment", "parts/part1.zip!/inside/readme.txt": "name",
        }
        for rel, kind in want.items():
            hits = self.hits_for(out, rel)
            self.assertTrue(hits, "no hit for %s\n%s" % (rel, out))
            self.assertTrue(any((": %s" % kind) in h for h in hits), "%s: wanted kind %r, got %r" % (rel, kind, hits))
        for rel in ("scripts/lib/hc_clean.luau", "texts/allowed.txt", "bin/carnames.asi", "parts/part1.zip!/inside/clean.txt"):
            self.assertEqual(self.hits_for(out, rel), [], "clean file reported: %s" % rel)
        # the zip entry in .data is named as a run file and not opened, settings/paths.ini names the private path too
        self.assertTrue(any("run file" in h for h in self.hits_for(out, "parts/part1.zip!/inside/scripts/.data/state.json")), out)
        self.assertTrue(any(": path:" in h for h in self.hits_for(out, "settings/paths.ini")), out)
        # a run file is reported once, by its name, however much its content holds
        self.assertEqual(len(self.hits_for(out, "vise.log")), 1, out)
        self.assertEqual(len(self.hits_for(out, "plugins/spotify_radio/soloist/data/library.json")), 0, "it was opened:\n" + out)

    def test_nothing_private_is_printed_in_full(self):
        code, out = self.run_tool(self.folder)
        low = out.lower()
        for secret in (NAME, SURNAME, EMAIL, HOST, "192.168.44.201", "3C:5A:B4:9F:12:7E", "ghp_" + "a1" * 20, "hunter2x", "76561198012345678", "1aBcDeFgHiJk"):
            self.assertNotIn(secret.lower(), low, "printed in full: " + secret[:3] + "...")
        # the user folder is shown as <user>, also inside paths in the hits
        self.assertNotIn((os.sep + USER + os.sep).lower(), low.replace(self.folder.lower(), ""))
        self.assertIn("<user>", out)

    def test_a_clean_folder_exits_0(self):
        clean = os.path.join(self.root, "clean")
        os.makedirs(os.path.join(clean, "scripts"), exist_ok=True)
        with open(os.path.join(clean, "scripts", "x.luau"), "w") as f:
            f.write("return 1 -- version 1.0.2.1\n")
        with open(os.path.join(clean, "readme.txt"), "w") as f:
            f.write("Back up your saves in %LOCALAPPDATA%\\larp\\data first.\n")
        code, out = self.run_tool(clean)
        self.assertEqual(code, 0, out)
        self.assertIn("clean", out)

    def test_a_zip_given_by_itself(self):
        code, out = self.run_tool(os.path.join(self.folder, "parts", "part1.zip"))
        self.assertEqual(code, 1, out)
        self.assertIn("zip comment", out)

    def test_without_patterns_file_it_stops(self):
        code, out = self.run_tool(self.folder, patterns=os.path.join(self.root, "missing.txt"))
        self.assertEqual(code, 2, out)
        self.assertIn("No patterns file", out)

    def test_the_command_line_exits_1_on_a_hit(self):
        r = subprocess.run([sys.executable, "-I", TOOL, "--patterns", self.pat, os.path.join(self.folder, "texts", "ip.txt")], capture_output=True, text=True, encoding="utf-8")
        self.assertEqual(r.returncode, 1, r.stdout + r.stderr)
        self.assertIn("ip address", r.stdout)


    def test_a_letter_the_console_does_not_know_stops_nothing(self):
        # Windows gives a pipe the old code page: the list broke off at such a hit, and the ones after it were never seen
        d = os.path.join(self.root, "letters")
        os.makedirs(d, exist_ok=True)
        for name in ("a.ini", "b.ini"):
            with open(os.path.join(d, name), "w", encoding="utf-8") as f:
                f.write("x = D:\\Gry\\\u0141\u00f3d\u017a\\plugins\n")
        r = subprocess.run([sys.executable, TOOL, "--patterns", self.pat, d], capture_output=True, env=dict(os.environ, PYTHONIOENCODING="cp1252"))
        self.assertEqual((r.returncode, r.stderr), (1, b""))
        self.assertIn(b"b.ini:1: absolute path", r.stdout)
        self.assertIn(b"NOT CLEAN", r.stdout)

    def test_the_same_bytes_are_searched_once_when_clean_and_everywhere_when_not(self):
        d = os.path.join(self.root, "twice")
        os.makedirs(d, exist_ok=True)
        good, bad = b"MZ" + b"nothing here " * 50, ("owner " + NAME + "\n").encode()
        for n in ("one.zip", "two.zip"):
            with zipfile.ZipFile(os.path.join(d, n), "w") as z:
                z.writestr("a.dll", good)
                z.writestr("allowed.txt" if n == "one.zip" else "other.txt", bad)       # allowed there, not here
        rep, real, asked = pii_check.Report(pii_check.Patterns(self.pat)), pii_check.scan_bytes, []
        pii_check.scan_bytes = lambda r, where, data, offset=0: (asked.append(where), real(r, where, data, offset))
        try:
            pii_check.scan_folder(rep, d, False)
        finally:
            pii_check.scan_bytes = real
        self.assertEqual(len([w for w in asked if w.endswith("a.dll")]), 1, asked)
        self.assertEqual(rep.files, 4)
        self.assertTrue(any("two.zip!/other.txt" in x for x in rep.lines), rep.lines)
        self.assertFalse(any("one.zip" in x for x in rep.lines), rep.lines)


if __name__ == "__main__":
    unittest.main(verbosity=1)
