# Writes docs/sheets/*.md from the sheet saved as .xlsx. The sheet is the original, these are copies to read.
# Usage: python3 tools/sheet_copy.py <sheet.xlsx> "<date>"      (needs openpyxl)
import sys, os, datetime
from openpyxl import load_workbook
BOOK, WHEN = load_workbook(sys.argv[1], data_only=True), sys.argv[2]
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "sheets")

def text(v):
    if v is None: return ""
    if isinstance(v, (datetime.datetime, datetime.date)): return "%s %d" % (v.strftime("%b"), v.day)
    if isinstance(v, float) and v == int(v): v = int(v)
    return " ".join(str(v).replace("|", "/").split())

def rows(tab):
    all_rows = [[text(c) for c in r] for r in BOOK[tab].iter_rows(values_only=True)]
    head = [h for h in all_rows[0] if h]
    return head, [r[:len(head)] for r in all_rows[1:] if any(r)]

def table(head, body): return "\n".join(["| " + " | ".join(head) + " |", "|" + "---|" * len(head)] + ["| " + " | ".join(r) + " |" for r in body]) + "\n"

def pick(tab, cols, keep=lambda r: True):
    head, body = rows(tab)
    at = [head.index(c) for c in cols]
    return table(cols, [[r[i] for i in at] for r in body if keep(r)])

def write(name, title, *parts):
    note = "Copied from the sheet on %s. The sheet is the original.\n" % WHEN
    with open(os.path.join(OUT, name), "w", encoding="utf8", newline="\n") as f: f.write("\n".join(["# " + title + "\n", note] + list(parts)))

STATUS = ["New", "Open", "Fixed, test it", "Fixed", "Leave it"]
head, body = rows("Bugs")
lost = [r[0] for r in body if r[2] not in STATUS]
if lost: sys.exit("bugs with an unknown status: %s" % lost)
parts = ["**Open** = still broken, or repaired but never run in the game. **Fixed, test it** = repaired, not proven in the owner's game. **Leave it** = stays as it is.\n"]
for s in STATUS:
    if any(r[2] == s for r in body): parts.append("## %s\n\n%s" % (s, pick("Bugs", ["Bug", "What happened", "When", "What Albert knows"], lambda r, s=s: r[2] == s)))
write("bugs.md", "Bugs", *parts)
write("tested.md", "Tested", "## Still to try\n\n" + pick("Test", ["Nr", "Test", "How", "When"], lambda r: r[3] != "Works"), "## Results\n\n" + pick("Tested", ["Test", "Result", "Notes"]))
write("coming-next.md", "Coming next", "Ideas and plans. Nothing here is promised.\n", pick("Coming next", ["What", "Status", "Still to do", "Details", "When"]))
for tab, name in (("Versions", "versions.md"), ("Test 0.2.1", "test-0.2.1.md"), ("Players", "players.md"), ("Questions", "questions.md"), ("Assets", "assets.md"), ("Where is what", "where-is-what.md"), ("Polish", "polish.md"), ("HustleCity functions", "functions.md")):
    write(name, tab, table(*rows(tab)))
