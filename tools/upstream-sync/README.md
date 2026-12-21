# Bringing a new PhoneBox release into RevBox

RevBox is a renamed copy of [PhoneBox](https://github.com/ersinkoc/phonebox) (MIT, Ersin KOÇ). To take a new upstream
release `vNEW` after the last one synced, `vOLD`:

1. Clone upstream twice and rename both releases the same way:
   ```
   git clone https://github.com/ersinkoc/phonebox /tmp/up
   git clone /tmp/up /tmp/rb  && cd /tmp/rb  && git checkout vOLD && git checkout -b base && python3 <repo>/tools/upstream-sync/rebrand.py /tmp/rb soyarthurac && git add -A && git commit -m old
   git clone /tmp/up /tmp/rb7 && cd /tmp/rb7 && git checkout vNEW && python3 <repo>/tools/upstream-sync/rebrand.py /tmp/rb7 soyarthurac && git add -A && git commit -m new
   cd /tmp/rb && git rm -rq . && git --work-tree=/tmp/rb --git-dir=/tmp/rb7/.git checkout HEAD -- . && git add -A && git commit -m new
   ```
2. In RevBox: `git fetch /tmp/rb base && git cherry-pick --no-commit FETCH_HEAD`.
3. Ignored `*.txt` files (licence texts) show as deleted: `git checkout HEAD -- <them>`.
4. Resolve conflicts, keeping RevBox's own work: its themes (revbox, nord … hyperos) next to upstream's, the Home
   template, the calendar Join button, the 30-minute update check, the version numbers. `hunks.py` lists conflicts and
   `pick.py file o,t,b` takes ours, theirs or both per hunk.
5. Ports: `sed -E 's/\b876([5-7])\b/2776\1/g; s/\b8790\b/27770/g'` on the changed files (not CHANGELOG.md); delete
   `packaging/winget/manifests`; replace "RevBox Games Tab" with the add-on's real name "PhoneBox Games Tab".
6. Update the README counts, add a line to the next RevBox CHANGELOG section, run `python3 tools/check-release.py`,
   the agent tests and the UI tests, then release as usual.

Last synced: PhoneBox 0.12.0.
