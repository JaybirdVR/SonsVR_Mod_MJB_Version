# SonsVR Agent Infrastructure & Renderer Architecture Program

## Purpose

Before continuing broad debugging of SonsVR, build a controlled research and development environment that minimizes GPT Work token consumption, preserves known-good behavior, and determines whether the inherited VR rendering architecture should be retained, partially replaced, or abandoned.

The project is not committed to the inherited manual-eye/OpenVR rendering architecture.

Existing systems may be retained, rewritten, transplanted, or removed when evidence supports doing so.

## Current Strategic Question

SonsVR currently relies heavily on manually rendered VR eye cameras and explicit VR presentation logic.

Several persistent defects involve behavior present on the authored desktop camera but absent or incorrect in the VR eyes, including:

- HDRP/custom-pass effects;
- underwater presentation;
- overlays/canvases;
- cinematic camera transitions;
- blackout/fade behavior.

Before continuing to patch these individually, determine whether the renderer architecture itself is creating unnecessary complexity.

## Core Development Model

Use three layers of computation.

### Layer A — Deterministic local tooling

Use normal software rather than an LLM whenever possible.

Responsibilities include:

- source search;
- SQLite queries;
- Git diffs;
- DLL hashes;
- log slicing;
- runtime-state collection;
- type/method extraction;
- AssetRipper catalog queries;
- ILSpyCmd decompilation;
- build execution.

This layer should reduce raw data before any model sees it.

### Layer B — Local Qwen research agent

Use the local Qwen 3.6 27B model for high-volume reading, classification, comparison, and preliminary analysis.

Qwen may consume:

- large but bounded source sets;
- external repositories;
- decompiled code;
- log excerpts;
- AssetRipper search results;
- historical implementations;
- architecture documentation.

Qwen should produce compact research packets rather than directly modifying production SonsVR code by default.

### Layer C — GPT Work / Codex

Use GPT Work for:

- difficult architectural reasoning;
- resolving ambiguities remaining after local research;
- consequential code changes;
- narrow debugging;
- implementing fixes;
- compilation and staging;
- final architecture decisions.

Default bounded task:

`inspect narrowly → determine supported cause → implement smallest correction → build staged DLL → hash → stop`

Only the user deploys DLLs to the installed game.

---

# Phase 0 — Local Qwen Research Preprocessor

## Goal

Turn the local Qwen 3.6 27B model into the default bulk-context processor for SonsVR.

## Deliverables

Create a reusable Qwen research skill/system instruction that defines its role as a research analyst rather than an unrestricted coding agent.

Suggested workspace:

```text
Research/
    Queue/
    Working/
    Packets/
    Sources/
    Architecture/
    TheForest/
    Runtime/
```

## Standard Research Packet

Every substantial Qwen research job should produce:

```text
Research question

Sources examined

Observed facts

Relevant files/types/methods

Important excerpts or code locations

Interpretation

Competing hypotheses

Uncertainties

Recommended next investigation

Recommended GPT Work inputs

Files/types GPT Work should inspect

Files/types GPT Work should NOT inspect
```

Facts and interpretations must remain separate.

## Tools to expose to Qwen

Prefer narrow tools rather than unrestricted browsing.

High-value capabilities:

- filesystem search/read;
- repository search;
- Git diff/log;
- SQLite query;
- ILSpyCmd wrappers;
- AssetRipper catalog query;
- bounded MelonLoader log query;
- source-tree search;
- web/repository research where available.

Qwen should not receive deployment capability.

## Token-control rule

Qwen handles bulk processing whenever a task requires reading approximately:

- an external repository;
- thousands of AssetRipper records;
- large logs;
- large diffs;
- multiple reference implementations;
- significant decompiled code.

GPT Work should receive the resulting packet plus only the specific supporting source required.

## Overnight suitability

Phase 0 establishes jobs that can safely run unattended.

Examples:

- compare several VR framework repositories;
- classify all VR-related The Forest types;
- summarize references to `VRPlayerControl`;
- catalog custom-pass behavior;
- cluster MelonLoader exceptions by subsystem;
- build cross-reference indexes.

---

# Phase 1 — Build the `sons-vr-debug` Skill

## Goal

Make the project's operating rules reusable so they do not have to be repasted into every Work thread.

## Skill contents

The skill should encode:

### Project semantics

- boot/attacker is a specific cinematic sequence;
- `MainCameraFP` does not inherently mean gameplay;
- native cutscene state ending does not inherently mean interactive gameplay;
- opening branch cinematics and gameplay are separate ownership states.

### Scope rules

- one defect per normal task;
- do not opportunistically fix unrelated discoveries;
- unrelated discoveries go into Parking Lot;
- begin with targeted search rather than whole-repository inspection;
- use known-good builds as regression boundaries.

### Evidence hierarchy

Prefer:

1. current runtime evidence;
2. current local source;
3. current game dump;
4. current AssetRipper export;
5. The Forest/reference implementations;
6. historical dumps.

Reference implementations inform architecture but do not prove current Sons behavior.

### Normal task lifecycle

```text
identify named defect
↓
query bounded evidence
↓
find supported cause
↓
implement smallest correction
↓
build Debug / DeployToGame=false
↓
hash staged DLL
↓
record provenance
↓
STOP
```

### Safety boundaries

Work may:

- edit source;
- compile;
- stage;
- hash.

Work may never deploy into the installed Steam game directory.

---

# Phase 2 — Curated Runtime MCP

## Goal

Replace unrestricted runtime exploration with a small structured API.

The existing UnityExplorer/live bridge remains useful infrastructure, but Work should not ordinarily receive unlimited traversal of the complete live object graph.

## Initial runtime tools

Target approximately 10–15 high-value operations:

```text
runtime.get_status
runtime.get_opening_state
runtime.get_camera_state
runtime.list_enabled_cameras
runtime.get_vr_rig_state
runtime.get_hmd_pose
runtime.find_object
runtime.inspect_component
runtime.get_object_hierarchy
runtime.recent_camera_transitions
runtime.watch_properties
runtime.get_input_ownership
runtime.get_cutscene_state
```

## Design rule

Every call should:

- have bounded output;
- support exact object/type filtering;
- return structured data where possible;
- avoid dumping entire hierarchies.

## Escalation

Unrestricted UnityExplorer inspection remains available only when the curated runtime API cannot answer a clearly identified question.

---

# Phase 3 — Research MCP

## Goal

Give Qwen and Work one controlled interface to static game evidence.

## Data sources

- current Sons game dump;
- DummyDll;
- ISIL;
- AssetRipper SQLite catalog;
- slim AssetRipper research export;
- eventually The Forest research corpus;
- ILSpyCmd.

## Initial tools

```text
research.asset_search
research.asset_hierarchy
research.asset_references
research.find_component
research.find_type
research.find_method
research.decompile_type
research.decompile_method
research.search_isil
research.compare_types
```

## Important distinction

The research API should identify source provenance with every result:

```text
CURRENT_RUNTIME
CURRENT_SONS_DUMP
CURRENT_ASSETRIPPER
THE_FOREST_REFERENCE
HISTORICAL_SONS_REFERENCE
EXTERNAL_FRAMEWORK
```

This prevents an agent from mistaking architectural precedent for evidence about the current game.

---

# Phase 4 — ILSpyCmd Integration

## Goal

Make targeted decompilation cheap.

Do not expose entire assemblies by default.

## Operations

```text
decompile_type(assembly, type)
decompile_method(assembly, type, method)
search_types(query)
search_members(query)
```

## Output limits

Large classes should be summarized/indexed first.

The model should request specific methods after seeing the member list.

Desired sequence:

```text
search
→ identify type
→ list members
→ decompile one relevant method
```

rather than:

```text
decompile 40,000-line assembly
→ feed entire output to model
```

---

# Phase 5 — MelonLoader Log MCP

## Goal

Never ask an expensive model to casually read an entire MelonLoader log.

## Operations

```text
logs.search
logs.window
logs.exceptions
logs.camera_transitions
logs.state_transitions
logs.before_after
logs.session_summary
```

Examples:

```text
logs.window(
    start="20:05:45",
    end="20:06:15"
)
```

or:

```text
logs.before_after(
    match="Authored blackout",
    before=25,
    after=50
)
```

## Qwen role

For complicated runtime sessions:

raw bounded log results → Qwen chronology → compact research packet → Work.

---

# Phase 6 — Build & Provenance MCP

## Goal

Turn every experimental DLL into a reproducible regression point.

## Operations

```text
build.git_state
build.debug
build.hash_staged
build.hash_installed
build.compare_hashes
build.record
build.lookup
build.diff
```

There must deliberately be no deployment operation.

## Build record

Every staged test build should record:

```text
DLL SHA-256
Git commit
dirty/clean status
working-tree diff identifier
build timestamp
stated purpose
files changed
test outcome
known passes
known failures
```

Example:

```text
6DB4EE38...
Purpose: emergency-pouch orientation
Result:
    pickup PASS
    crash POV PASS
    pre-boot flash FAIL
    underwater FAIL
```

This should eventually make questions such as:

> What changed between the last build with correct ocean POV and the first build with premature blackout?

machine-queryable.

---

# Phase 7 — The Forest VR Research Corpus

## Goal

Use Endnight's own prior VR implementation as a first-party architectural reference for SonsVR.

## Acquisition

The user owns The Forest and can run AssetRipper locally.

Do not create a permanently huge research export unless necessary.

## Process

### Stage A

Run AssetRipper against The Forest.

Temporarily retain the full export.

### Stage B

Build a searchable SQLite catalog equivalent to the SonsVR catalog.

### Stage C

Create:

```text
TheForestVRResearchSlim/
```

Prefer retaining:

- scenes/hierarchy metadata;
- prefabs;
- serialized MonoBehaviours;
- VR-related scripts/types;
- player controllers;
- camera objects;
- canvases/UI;
- inventory systems;
- SteamVR/OpenVR components;
- hand/controller systems;
- input systems;
- interaction systems;
- relevant materials/shaders;
- animation controllers where VR behavior requires them.

Initially discard or avoid duplicating bulky unrelated:

- textures;
- audio;
- vegetation;
- terrain payloads;
- generic meshes;
- unrelated animations.

Keep the original extraction until the slim corpus is verified.

## Managed assemblies

Use ILSpy/ILSpyCmd aggressively if The Forest exposes managed Mono game assemblies.

High-priority searches:

```text
VR
VRPlayer
VRPlayerControl
SteamVR
OpenVR
TrackedObject
VRCamera
VRHand
Inventory
InventoryCursor
Cutscene
PauseMenu
Hud
Canvas
PlayerControl
```

## Research targets

Study how The Forest solves:

- inventory mat interaction;
- controller rays;
- UI;
- camera ownership;
- cutscenes;
- hands;
- held items;
- controller input;
- locomotion;
- crouching;
- recentering;
- pause/options;
- interaction sight.

Do not assume Sons can use identical code.

---

# Phase 8 — Renderer Architecture Research

## Goal

Determine whether the current SonsVR rendering core should survive.

## Candidates

At minimum compare:

### A — Current inherited SonsVR renderer

Manual VR eye cameras plus render textures and OpenVR compositor submission.

### B — UnityVRMod

Study both OpenXR and OpenVR approaches.

### C — UUVR

Study camera/XR injection architecture.

### D — Valve Unity XR/OpenVR architecture

Study Unity XR display-provider patterns.

### E — Other relevant runtime VR injection architectures

Examples may include:

- VRGIN lineage;
- SteamVR standalone IL2CPP implementations;
- useful modern Unity IL2CPP VR projects.

## Qwen overnight research job

This is an ideal long-running local task.

Qwen should inspect the repositories and produce:

```text
Research/Packets/renderer-architecture.md
```

## Required comparison

For each architecture determine:

- who owns stereo rendering;
- whether eyes are ordinary manually rendered Cameras or Unity XR views;
- how authored source-camera motion is inherited;
- how HMD-relative rotation is composed;
- how camera switching is handled;
- HDRP compatibility;
- custom-pass behavior;
- volume/post-processing behavior;
- screen-space UI behavior;
- cinematic compatibility;
- OpenXR/OpenVR requirements;
- IL2CPP runtime feasibility;
- required game/project modifications;
- single-pass stereo possibilities;
- dynamic resolution support;
- VRS/foveated rendering opportunities;
- likely compatibility with current SonsVR input systems;
- migration complexity.

## Output

Qwen should recommend:

- retain;
- selectively transplant;
- prototype;
- or reject

for each relevant technique.

Qwen does not make the final architecture decision.

---

# Phase 9 — Evaluate IvanMurzak Unity-MCP

## Goal

Determine whether IvanMurzak's runtime MCP capability adds useful functionality beyond the existing SonsVR bridge.

## Questions

Test whether it provides materially better:

- runtime reflection;
- component inspection;
- main-thread Unity operations;
- object lookup;
- custom runtime tools;
- structured MCP integration.

## Constraint

Do not expose its entire tool catalog merely because it exists.

If adopted, enable only tools that solve demonstrated gaps.

## Exit criterion

Either:

```text
ADOPT:
adds capability X/Y/Z not cleanly available through SonsVR runtime MCP
```

or:

```text
REJECT:
duplicates existing bridge without enough benefit
```

---

# Phase 10 — GPT Work Architecture Decision

## Goal

Use GPT Work for the high-value reasoning step after the expensive research has already occurred locally.

## Inputs

Work receives:

- renderer architecture research packet;
- selected source excerpts;
- relevant current SonsVR renderer code;
- relevant runtime evidence;
- The Forest reference findings where applicable.

It should not begin by independently crawling every repository.

## Required decision

Choose among:

### A
Retain current renderer and repair/modernize it.

### B
Retain portions but replace major rendering components.

### C
Prototype a Unity XR/OpenXR-style renderer alongside the current renderer.

### D
Migrate toward an external architecture such as UnityVRMod/UUVR-derived techniques.

### E
Run two bounded prototypes because evidence cannot distinguish safely.

## Decision criteria

Prioritize:

- native HDRP behavior;
- cinematic correctness;
- UI compatibility;
- maintainability;
- performance;
- OpenXR viability;
- mod distributability;
- resilience to game updates;
- ability to preserve current working systems.

Do not favor the inherited architecture merely because it already exists.

---

# Phase 11 — Performance Architecture

Start only after the renderer direction is known.

Investigate:

- single-pass stereo;
- OpenXR-native optimization opportunities;
- dynamic resolution;
- fixed foveated rendering;
- Variable Rate Shading;
- eye-tracked foveation where applicable;
- texture/render-target reuse;
- compositor overhead;
- unnecessary duplicate desktop/VR rendering.

Do not deeply optimize a renderer scheduled for replacement.

---

# Resource/Token Policy

## Deterministic tools first

Do not use an LLM to perform operations easily handled by:

- grep;
- SQLite;
- Git;
- hashes;
- structured APIs;
- ILSpyCmd;
- log parsers.

## Qwen before GPT Work

Use Qwen whenever substantial bulk reading or classification is foreseeable.

## GPT Work escalation

Use Work when:

- code must be changed;
- architectural judgment is consequential;
- evidence remains ambiguous;
- local-model analysis conflicts with runtime evidence.

## Exploration budget

A Work task that has made approximately 5–8 broad exploratory tool calls without materially narrowing the problem should stop and reassess rather than continue consuming context indefinitely.

## Runtime observation

Do not leave Work freely watching gameplay.

Capture bounded:

- timestamps;
- transitions;
- named properties;
- screenshots when materially useful.

---

# Overnight Research Queue

Long-running work should preferentially run locally on Qwen.

Good overnight jobs include:

### Renderer comparison

Read UnityVRMod, UUVR, current SonsVR renderer, Valve/OpenVR reference implementations, and selected Unity XR material.

Produce the renderer architecture packet.

### The Forest VR map

Search/decompile/index all VR-related The Forest classes.

Produce:

```text
forest-vr-class-map.md
```

### Sons ↔ Forest cross-reference

Match surviving Sons types/fields against The Forest counterparts.

Produce:

```text
forest-sonsvr-lineage.md
```

### Current renderer map

Trace the complete SonsVR render lifecycle:

```text
HMD pose
→ source camera selection
→ VR body/reference
→ eye pose
→ Camera.Render
→ HDRP/custom pass
→ render texture
→ OpenVR submission
```

Produce:

```text
current-render-pipeline.md
```

### Known visual defects

Use existing evidence to create separate packets for:

```text
ocean-underwater.md
ocean-persistent-overlay.md
preboot-flicker.md
```

Do not fix them yet.

---

# Immediate Execution Order

Start now with:

1. Configure Qwen research workspace and instruction set.
2. Give Qwen safe local search/query tools.
3. Define Research Packet schema.
4. Build the first AssetRipper/SQLite and ILSpy wrappers.
5. Begin renderer-framework downloads/indexing.
6. Queue renderer architecture research overnight.
7. Begin The Forest extraction/catalog work.
8. Build the SonsVR Work skill while Qwen processes research.
9. Curate the existing runtime bridge rather than replacing it.
10. Return to gameplay fixes only after the renderer architecture decision or if a bug blocks the architecture investigation itself.