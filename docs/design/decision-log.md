# Decision log

Newest first. Add a row whenever an open question is answered.

| Date | Decision | Reason |
| --- | --- | --- |
| 2026-12-10 | The design document lives in the repository under `docs/design/` and changes through pull requests | Agents and humans working in the repo can read it and record decisions next to the code |
| 2026-12-10 | Before implementing a feature or behaviour change, agents trace its knock-on effects and ask the design questions it raises; they decide only banal choices themselves | Requests often have indirect consequences that are design decisions; see `.claude/skills/analyze-before-implementing` |
| 2026-12-10 | Tests stay small and fast: core rules on very short history spans and small worlds. No full-history snapshot tests; the history snapshot covers ten years of seed 1 | A slow suite gets run less; short spans still catch determinism changes |
| 2026-12-10 | Figures have male or female sex. Only partnered opposite-sex couples have children, and partnering is not guaranteed (about 3–15% a year, scaled by sociability). A dead leader's seat goes to the eldest adult child, else the surviving partner, else the resident with the best ambition plus loyalty, else a newly emerged figure | Simple, believable family lines that can produce succession stories |
| 2026-12-10 | The legends viewer was built before figures (build step 11 ahead of step 6) | Read the generated history early, while it is still simple |
| 2026-12-10 | No leader-led war parties for now: in the prototype, settlements are attacked only by individual figures such as dragons | Favor simple starts and add complexity step by step |
| 2026-12-10 | Figures track family and close friends; a killed relative or friend can trigger revenge, more likely with aggressive, loyal, courageous personalities. Rumors are not distorted for now (always true). A leader plus a couple of notables per settlement | Relationships drive multi-generation stories; keep rumors simple first and add distortion later |
| 2026-12-10 | History prototype specification agreed (see Pillar 2): 64×64 regions, 200 years monthly, humans/orcs/dragons, tiered fidelity, utility AI, limited knowledge with rumors | Smallest simulation that can produce the dragon-and-orc kind of story, then grow step by step |
| 2026-12-10 | History simulates on a coarse region grid; local tile maps are generated from region data and history on demand. First prototype is scoped small, then expanded | Centuries of history at tile level would be far too slow, and history decisions do not need tile detail |
| 2026-12-10 | History is pure simulation: nothing templated or scripted. Entity kinds are predefined data with traits; individuals get generated personalities and goals and act on them | Stories must be real consequences of entities acting, so the world is truly causal and surprising |
| 2026-12-09 | C# on the newest .NET (11) with MonoGame DesktopGL, using MonoGame's code-based Content Builder rather than the old MGCB pipeline | Familiar language, mature 2D framework with an active roadmap; Rust was rejected over crate maturity, C++ with SDL3 was the runner-up |
| 2026-12-09 | Framework APIs (such as MonoGame) are used only in the platform and renderer layers; world gen, simulation and gameplay are fully separate from them | Keeps game logic testable and headless, and the framework replaceable |
| 2026-12-09 | Milestone 1 is an engine vertical slice with no gameplay | Prove the foundation (window, tile map, rendering) before building systems on it |
| 2026-12-09 | Build a custom engine from scratch | Full control over a simulation-heavy design and a codebase we understand end to end |
| 2026-12-09 | Quality and readability take priority over speed; no deadline | The codebase must stay navigable for both human and AI contributors |
| 2026-12-09 | Single controllable character in a procedurally generated world with simulated history | Core vision |
