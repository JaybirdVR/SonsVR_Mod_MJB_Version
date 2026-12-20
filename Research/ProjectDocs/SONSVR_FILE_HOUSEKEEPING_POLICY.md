# SonsVR File Housekeeping Policy

## Purpose

Prevent agents, scripts, research jobs, build tools, and GPT Work from scattering temporary, generated, duplicate, or abandoned files across the SonsVR project and surrounding drives.

This policy is mandatory for all SonsVR work.

---

# 1. Core Rule

**Every created file must have an intentional home before it is created.**

Do not create convenience files in:
- repository root;
- user profile directories;
- Desktop;
- Downloads;
- arbitrary drive roots;
- unrelated project folders;
- installed game directories;
- source directories when the file is only temporary research output.

If a file does not yet have a permanent destination, it belongs under the project temporary workspace.

---

# 2. Approved File Zones

Use these project-owned locations.

```text
Research/
    Queue/
    Working/
    Packets/
    Sources/
    Architecture/
    TheForest/
    Runtime/

Artifacts/
    Builds/
    Logs/
    Reports/
    Exports/

Temp/
    Agent/
    Build/
    Extract/
    Download/
    Scratch/

Archive/
```

Existing SonsVR research directories remain authoritative.

## `Research/`

Use only for research material that should survive the current task.

- `Research/Queue/` — queued research jobs and manifests.
- `Research/Working/` — active research notes that may still change.
- `Research/Packets/` — completed compact research packets.
- `Research/Sources/` — intentionally retained source material.
- `Research/Architecture/` — architecture analyses and decisions.
- `Research/TheForest/` — retained The Forest reference material.
- `Research/Runtime/` — retained bounded runtime evidence.

## `Artifacts/`

Use for durable generated outputs that are not source code.

- `Artifacts/Builds/` — staged DLLs and build provenance.
- `Artifacts/Logs/` — deliberately retained logs or trimmed log extracts.
- `Artifacts/Reports/` — generated reports intended to be kept.
- `Artifacts/Exports/` — deliberate exports for another tool or workflow.

## `Temp/`

Everything disposable goes here.

- `Temp/Agent/` — temporary files created by GPT/Qwen/agent workflows.
- `Temp/Build/` — disposable build intermediates not owned by the normal build system.
- `Temp/Extract/` — temporary decompilation/extraction output.
- `Temp/Download/` — temporary downloaded repositories/packages/files.
- `Temp/Scratch/` — one-off scratch files.

**Anything in `Temp/` is presumed disposable.**

## `Archive/`

Use only for superseded material that must intentionally be retained.

Do not use `Archive/` as a dumping ground.

---

# 3. Repository Root Rule

The SonsVR repository root may contain only:

- normal repository source/configuration files;
- documented top-level project files;
- intentionally approved permanent directories.

Agents must not leave:

- `.txt` scratch notes;
- copied logs;
- extracted source dumps;
- temporary JSON;
- generated CSV;
- downloaded ZIP files;
- random Markdown reports;
- duplicate DLLs;
- test scripts;
- backup files such as `.bak`, `.old`, `.tmp`, or numbered copies.

Temporary material goes under `Temp/`.

Durable research output goes under `Research/` or `Artifacts/`.

---

# 4. Before Creating a File

Before any tool creates a file, determine:

1. Is it source code that belongs in the repository?
2. Is it durable research?
3. Is it a durable artifact?
4. Is it temporary?

Then place it accordingly.

If none applies, do not create the file.

For agent-driven work, filenames should be deliberate and descriptive rather than generic names such as:

```text
output.txt
result.md
temp.json
test2.py
newfile.cs
notes.txt
```

Prefer names such as:

```text
renderer-architecture.md
forest-vr-class-map.md
opening-camera-runtime-2026-08-08.json
SonsVR.Debug.6DB4EE38.dll
```

---

# 5. Task Workspace Rule

A substantial task that needs multiple temporary files should use one task directory:

```text
Temp/Agent/<YYYY-MM-DD>-<short-task-name>/
```

Example:

```text
Temp/Agent/2026-08-08-renderer-research/
```

All scratch material for that task goes inside that directory.

Do not create five temporary directories for one task.

---

# 6. Cleanup Is Part of the Task

A task is not complete merely because its code, research, or build succeeded.

Before stopping, the agent must:

1. identify files it created;
2. move permanent outputs to their approved destinations;
3. delete disposable files it created;
4. remove empty temporary directories it created;
5. report any intentionally retained temporary material;
6. leave unrelated pre-existing files untouched.

**Creating a file creates a cleanup obligation.**

---

# 7. Safe Deletion Boundary

Agents may automatically delete only files that meet at least one of these conditions:

- created by the current task;
- inside the current task's `Temp/Agent/...` directory;
- explicitly marked disposable by the current workflow.

Do not automatically delete:

- pre-existing user files;
- unknown files;
- repository source;
- user-authored notes;
- game files;
- downloaded evidence that may be the only copy;
- files outside the project workspace.

If ownership is uncertain, report the file rather than deleting it.

---

# 8. Downloads and External Repositories

External repositories and large research downloads must not be scattered around the machine.

Temporary clones/downloads go under:

```text
Temp/Download/
```

If they become intentional long-term research sources, move them to:

```text
Research/Sources/
```

Do not retain both a temporary copy and a permanent copy unless there is a documented reason.

---

# 9. Decompiled / Extracted Material

Temporary ILSpy, AssetRipper, archive, or source extraction output goes under:

```text
Temp/Extract/
```

Only the specifically retained evidence moves into:

```text
Research/Sources/
Research/TheForest/
Research/Packets/
```

Do not leave full decompilation dumps beside production source.

The preferred workflow remains:

```text
search
→ identify target
→ extract/decompile narrowly
→ retain only useful evidence
→ delete disposable extraction output
```

---

# 10. Logs

Raw logs should remain in their normal application-owned location unless a task needs a bounded copy.

A copied or sliced log created for research goes to:

```text
Temp/Agent/<task>/
```

If it is important evidence, move the final bounded extract to:

```text
Artifacts/Logs/
```

Do not duplicate entire large logs without a concrete reason.

---

# 11. Builds

Experimental SonsVR DLLs must use the established staged-build workflow.

Permanent staged build artifacts belong under the project's designated build/staging location or:

```text
Artifacts/Builds/
```

Every retained experimental build should have provenance.

At minimum:

```text
DLL SHA-256
Git commit
dirty/clean status
purpose
files changed
test result
```

Never use the installed Steam game directory as an artifact archive.

Agents do not deploy DLLs into the installed game.

---

# 12. Research Packet Lifecycle

Qwen research should follow:

```text
Research/Queue/
    ↓
Research/Working/
    ↓
Research/Packets/
```

When a packet is complete:

- retain the packet;
- retain only necessary supporting evidence;
- remove disposable intermediate material from `Research/Working/` or move it to `Archive/` only when there is a reason to preserve it.

The current Qwen ledger is a durable record and should not be recreated as multiple near-duplicate files.

---

# 13. Duplicate Prevention

Before creating a durable report, ledger, packet, or architecture file:

1. check whether the intended file already exists;
2. update the existing canonical file when appropriate;
3. create a new version only when preserving historical state is intentional.

Do not create patterns such as:

```text
report.md
report2.md
report-final.md
report-final-final.md
report-new.md
```

Use Git history for versioning whenever the file is tracked.

---

# 14. Naming and Provenance

Generated files that are not self-explanatory should include enough information to trace their origin.

For dated evidence:

```text
<subject>-YYYY-MM-DD.<ext>
```

For build artifacts:

```text
<project>.<configuration>.<short-hash-or-purpose>.<ext>
```

For task directories:

```text
YYYY-MM-DD-<short-task-name>
```

Avoid timestamps in filenames unless multiple artifacts on the same day truly need distinction.

---

# 15. End-of-Task Housekeeping Report

Whenever a task creates files, the final handoff should state, compactly:

```text
Created:
- <path>

Modified:
- <path>

Retained temporary material:
- <path> — <reason>

Deleted during cleanup:
- <path or task temp directory>
```

If nothing was created, do not manufacture a housekeeping report.

---

# 16. Agent Instruction — Hard Requirement

For GPT Work, Codex, Qwen, scripts, and future agents:

> Do not create files opportunistically. Decide the destination first. Temporary files belong under the SonsVR `Temp/` workspace, preferably one task-scoped directory. Durable research belongs under `Research/`; durable generated artifacts belong under `Artifacts/`. Before completing any task, clean up disposable files you created and report the paths of permanent files you created or modified. Never delete pre-existing or uncertain user files merely to make the workspace look clean. Never leave random output files in repository roots, user folders, drive roots, Desktop, Downloads, source directories, or the installed game directory.

---

# 17. Recommended `.gitignore` Coverage

Where appropriate, the repository should ignore disposable project-owned workspace content such as:

```gitignore
Temp/
```

Additional generated directories should be ignored only after confirming they are not intended source or durable project evidence.

Do not blindly add `Research/` or `Artifacts/` to `.gitignore`; whether they are tracked should be an explicit project decision.

---

# 18. Cleanup Command Design

If a housekeeping script is added later, it must default to a safe mode.

Preferred operations:

```text
housekeeping scan
housekeeping list-temp
housekeeping clean-task <task>
housekeeping clean-temp
```

Safety requirements:

- default to showing what would be removed;
- operate only inside approved project temporary directories;
- never recurse into arbitrary user paths;
- never infer that an unknown file is disposable;
- require explicit action for broad cleanup.

---

# Definition of Done

A SonsVR task that created files is complete only when:

```text
useful output is in the correct permanent location
+
temporary task files are removed
+
unknown/pre-existing files are untouched
+
created/modified paths are reported
```

No more file confetti.
