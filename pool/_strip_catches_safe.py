# -*- coding: utf-8 -*-
from pathlib import Path
import subprocess

git = r"C:\Program Files\Git\cmd\git.exe"
repo = r"e:\pool\ClubManager"
controllers = Path(r"e:\pool\ClubManager\pool\Controllers")

def get_head(rel):
    p = subprocess.run([git, "-C", repo, "show", f"HEAD:{rel}"], capture_output=True)
    if p.returncode != 0:
        return None
    return p.stdout.decode("utf-8")

def strip_try_catch(src: str):
    """Remove try { body } catch (Exception ex) { ... ApiFailedResult ... ex.Message ... } keeping body."""
    out = []
    i = 0
    removed = 0
    n = len(src)
    while i < n:
        idx = src.find("try", i)
        if idx < 0:
            out.append(src[i:])
            break
        # prefix from line start must be whitespace only
        prev_nl = src.rfind("\n", 0, idx)
        prefix_start = 0 if prev_nl < 0 else prev_nl + 1
        prefix = src[prefix_start:idx]
        if prefix.strip() != "" or (idx + 3 < n and (src[idx+3].isalnum() or src[idx+3] == "_")):
            out.append(src[i:idx+3])
            i = idx + 3
            continue
        j = idx + 3
        while j < n and src[j] in " \t\r\n":
            j += 1
        if j >= n or src[j] != "{":
            out.append(src[i:idx+3])
            i = idx + 3
            continue
        # match try braces
        depth = 0
        k = j
        try_body_end = -1
        while k < n:
            if src[k] == "{":
                depth += 1
            elif src[k] == "}":
                depth -= 1
                if depth == 0:
                    try_body_end = k
                    break
            k += 1
        if try_body_end < 0:
            out.append(src[i:idx+3])
            i = idx + 3
            continue
        after = try_body_end + 1
        while after < n and src[after] in " \t\r\n":
            after += 1
        if not src.startswith("catch", after):
            out.append(src[i:idx+3])
            i = idx + 3
            continue
        paren = src.find("(", after)
        paren_end = src.find(")", paren)
        if paren < 0 or paren_end < 0:
            out.append(src[i:idx+3])
            i = idx + 3
            continue
        catch_type = src[paren+1:paren_end].strip()
        if catch_type != "Exception ex":
            out.append(src[i:idx+3])
            i = idx + 3
            continue
        c = paren_end + 1
        while c < n and src[c] in " \t\r\n":
            c += 1
        if c >= n or src[c] != "{":
            out.append(src[i:idx+3])
            i = idx + 3
            continue
        depth = 0
        ck = c
        catch_body_end = -1
        while ck < n:
            if src[ck] == "{":
                depth += 1
            elif src[ck] == "}":
                depth -= 1
                if depth == 0:
                    catch_body_end = ck
                    break
            ck += 1
        if catch_body_end < 0:
            out.append(src[i:idx+3])
            i = idx + 3
            continue
        catch_body = src[c+1:catch_body_end]
        if "ApiFailedResult" not in catch_body or "ex.Message" not in catch_body:
            out.append(src[i:idx+3])
            i = idx + 3
            continue
        try_body = src[j+1:try_body_end]
        out.append(src[i:idx])
        out.append(try_body)
        i = catch_body_end + 1
        removed += 1
    return "".join(out), removed

changed = []
# Process all controllers except BaseController: use working tree text
for path in sorted(controllers.glob("*.cs")):
    if path.name == "BaseController.cs":
        continue
    text = path.read_text(encoding="utf-8")
    if "catch (Exception" not in text and "catch(Exception" not in text:
        continue
    new_text, n = strip_try_catch(text)
    if n:
        path.write_text(new_text, encoding="utf-8", newline="\n")
        changed.append(f"{path.name}: {n}")

# Special: restore UserController from HEAD then strip (in case corrupted)
user_rel = "pool/Controllers/UserController.cs"
head = get_head(user_rel)
if head is not None:
    new_text, n = strip_try_catch(head)
    Path(r"e:\pool\ClubManager\pool\Controllers\UserController.cs").write_text(new_text, encoding="utf-8", newline="\n")
    # update changed entry
    changed = [c for c in changed if not c.startswith("UserController")]
    if n:
        changed.append(f"UserController.cs: {n}")

remaining = []
for path in sorted(controllers.glob("*.cs")):
    if path.name == "BaseController.cs":
        continue
    t = path.read_text(encoding="utf-8")
    if "catch (Exception" in t or "catch(Exception" in t:
        remaining.append(path.name)

out = Path(r"e:\pool\ClubManager\pool\_strip_catches_result.txt")
# Also list git-diff controllers for CHANGED context
diff = subprocess.run([git, "-C", repo, "diff", "--name-only", "--", "pool/Controllers"], capture_output=True, text=True)
diff_files = [ln.strip() for ln in diff.stdout.splitlines() if ln.strip()]

out.write_text(
    "CHANGED:\n" + ("\n".join(changed) if changed else "none")
    + "\n\nGIT_DIFF_CONTROLLERS:\n" + ("\n".join(diff_files) if diff_files else "none")
    + "\n\nREMAINING catch(Exception) outside BaseController:\n" + ("\n".join(remaining) if remaining else "none")
    + "\n\nNOTE: original python _strip_catches.py hung (catastrophic backtracking). Used brace-aware strip instead.\n",
    encoding="utf-8",
)
print(out.read_text(encoding="utf-8"))