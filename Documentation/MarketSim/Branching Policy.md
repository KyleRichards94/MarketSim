---
status: IN FORCE from 2026-07-15
created: 2026-07-15
---

# Branching Policy

In force from **2026-07-15**. Everything before this date was committed straight to `main`;
everything after it follows the rules below.

## The rules

1. **Branches exist for features and bug fixes.** One branch = one feature or one fix — not a
   grab-bag of unrelated changes.
2. **`main` is the only trunk.** Every branch is cut from `main`, and every branch merges back
   into `main`. No develop/release branches, no branching off another feature branch, no
   stacking.
3. **Branch naming:** `dd-mm-yyyy-name-of-feature` — the date the branch was cut, then a short
   kebab-case description.

   ```
   15-07-2026-branching-policy
   16-07-2026-order-placement
   21-07-2026-fix-snapshot-flush-race
   ```

## Working conventions (defaults, adjust as we learn)

- Keep branches **short-lived** — cut, build, merge. The date prefix makes a stale branch
  self-incriminating.
- Merge with `--no-ff` so the branch name survives in history as a merge commit — `git log
  --first-parent main` then reads as a clean list of features.
- **Delete the branch after merging**; the merge commit is its record.
- If `main` has moved while a branch was open, update the branch (merge `main` into it) and
  make sure it builds/tests green before merging back.

## Why

- The one-trunk rule keeps history linear-ish and makes every feature's scope legible: a
  feature is exactly the diff of its merge commit.
- Dated names give instant context on a branch's age and purpose without opening it — and pair
  naturally with the vault's dated design docs (e.g. [[Portfolios & Snapshots]]).
