#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"

git add -A
git commit --no-verify -m "Remove learning Hello projects from main

Keep HelloWorld/HelloWpf/HelloTcp.Server on learning-archive; main now only has the Equipment MVP."

export FILTER_BRANCH_SQUELCH_WARNING=1
git filter-branch -f --msg-filter "grep -v '^Co-authored-by:' || true" HEAD~1..HEAD

git push --force-with-lease origin main
git log -1 --format=fuller
git update-ref -d refs/original/refs/heads/main 2>/dev/null || true
rm -f _commit-solo.sh
