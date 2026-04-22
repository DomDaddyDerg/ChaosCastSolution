# Scenario Instructions

## Scenario
dotnet-version-upgrade — Upgrade all projects to .NET 10.0 LTS

## Strategy
**Selected**: All-At-Once
**Rationale**: 2 projects, one simple TFM bump on CakeBuild, main project already on net10.0.

### Execution Constraints
- Single atomic upgrade — all projects updated together
- Update TFMs, then packages, then restore and build
- Validate full solution build (0 errors) after upgrade
- Single commit at end of upgrade

## Preferences
- **Flow Mode**: Automatic
- **Commit Strategy**: Single Commit at End
- Target Framework: net10.0

## Source Control
- Source branch: `dev`
- Working branch: `upgrade-to-NET10`

## Key Decisions Log
- 2025-07-10: User confirmed upgrade to net10.0 (LTS). Automatic flow mode. Working branch: upgrade-to-NET10.
