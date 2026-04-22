# .NET Version Upgrade Plan

## Overview

**Target**: net10.0 (LTS)
**Scope**: 2 projects — CakeBuild (net8.0 → net10.0) and ChaosCast (already net10.0, no TFM changes needed)

### Selected Strategy
**All-At-Once** — All projects upgraded simultaneously in a single operation.
**Rationale**: 2 projects, straightforward upgrade — one TFM bump on CakeBuild and a NuGet package update. Minimal risk.

---

## Tasks

### 01-upgrade-cakebuild: Upgrade CakeBuild project to net10.0

CakeBuild currently targets net8.0 and must be updated to net10.0. This involves updating the TargetFramework in the project file and bumping any NuGet packages that have a recommended upgrade for net10.0 (NuGet.0002). The main project (TwitchVsIntegrationProject) is already on net10.0 and requires no TFM change, but should be checked for any package updates.

After updating both project files and packages, restore dependencies and build the full solution to confirm zero errors.

**Done when**: Both projects target net10.0, all recommended NuGet packages are updated, and the solution builds with 0 errors.

---

### 02-run-tests: Run tests and validate

After the upgrade is applied and the solution builds cleanly, run the full test suite to confirm no regressions were introduced by the TFM bump or package updates.

**Done when**: All tests pass (or any failures are pre-existing and documented).
