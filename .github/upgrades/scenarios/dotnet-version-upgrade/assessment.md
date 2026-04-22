# Projects and dependencies analysis

This document provides a comprehensive overview of the projects and their dependencies in the context of upgrading to .NETCoreApp,Version=v10.0.

## Table of Contents

- [Executive Summary](#executive-Summary)
  - [Highlevel Metrics](#highlevel-metrics)
  - [Projects Compatibility](#projects-compatibility)
  - [Package Compatibility](#package-compatibility)
  - [API Compatibility](#api-compatibility)
- [Aggregate NuGet packages details](#aggregate-nuget-packages-details)
- [Top API Migration Challenges](#top-api-migration-challenges)
  - [Technologies and Features](#technologies-and-features)
  - [Most Frequent API Issues](#most-frequent-api-issues)
- [Projects Relationship Graph](#projects-relationship-graph)
- [Project Details](#project-details)

  - [TwitchVsIntegrationProject\CakeBuild\CakeBuild.csproj](#twitchvsintegrationprojectcakebuildcakebuildcsproj)
  - [TwitchVsIntegrationProject\TwitchVsIntegrationProject\TwitchVsIntegrationProject.csproj](#twitchvsintegrationprojecttwitchvsintegrationprojecttwitchvsintegrationprojectcsproj)


## Executive Summary

### Highlevel Metrics

| Metric | Count | Status |
| :--- | :---: | :--- |
| Total Projects | 2 | 1 require upgrade |
| Total NuGet Packages | 3 | 1 need upgrade |
| Total Code Files | 41 |  |
| Total Code Files with Incidents | 1 |  |
| Total Lines of Code | 11776 |  |
| Total Number of Issues | 2 |  |
| Estimated LOC to modify | 0+ | at least 0.0% of codebase |

### Projects Compatibility

| Project | Target Framework | Difficulty | Package Issues | API Issues | Est. LOC Impact | Description |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| [TwitchVsIntegrationProject\CakeBuild\CakeBuild.csproj](#twitchvsintegrationprojectcakebuildcakebuildcsproj) | net8.0 | 🟢 Low | 1 | 0 |  | DotNetCoreApp, Sdk Style = True |
| [TwitchVsIntegrationProject\TwitchVsIntegrationProject\TwitchVsIntegrationProject.csproj](#twitchvsintegrationprojecttwitchvsintegrationprojecttwitchvsintegrationprojectcsproj) | net10.0 | ✅ None | 0 | 0 |  | ClassLibrary, Sdk Style = True |

### Package Compatibility

| Status | Count | Percentage |
| :--- | :---: | :---: |
| ✅ Compatible | 2 | 66.7% |
| ⚠️ Incompatible | 0 | 0.0% |
| 🔄 Upgrade Recommended | 1 | 33.3% |
| ***Total NuGet Packages*** | ***3*** | ***100%*** |

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 158 |  |
| ***Total APIs Analyzed*** | ***158*** |  |

## Aggregate NuGet packages details

| Package | Current Version | Suggested Version | Projects | Description |
| :--- | :---: | :---: | :--- | :--- |
| Cake.Frosting | 5.0.0 |  | [CakeBuild.csproj](#twitchvsintegrationprojectcakebuildcakebuildcsproj) | ✅Compatible |
| Cake.Json | 7.0.1 |  | [CakeBuild.csproj](#twitchvsintegrationprojectcakebuildcakebuildcsproj) | ✅Compatible |
| Newtonsoft.Json | 13.0.3 | 13.0.4 | [CakeBuild.csproj](#twitchvsintegrationprojectcakebuildcakebuildcsproj)<br/>[TwitchVsIntegrationProject.csproj](#twitchvsintegrationprojecttwitchvsintegrationprojecttwitchvsintegrationprojectcsproj) | NuGet package upgrade is recommended |

## Top API Migration Challenges

### Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |

### Most Frequent API Issues

| API | Count | Percentage | Category |
| :--- | :---: | :---: | :--- |

## Projects Relationship Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart LR
    P1["<b>📦&nbsp;CakeBuild.csproj</b><br/><small>net8.0</small>"]
    P2["<b>📦&nbsp;TwitchVsIntegrationProject.csproj</b><br/><small>net10.0</small>"]
    click P1 "#twitchvsintegrationprojectcakebuildcakebuildcsproj"
    click P2 "#twitchvsintegrationprojecttwitchvsintegrationprojecttwitchvsintegrationprojectcsproj"

```

## Project Details

<a id="twitchvsintegrationprojectcakebuildcakebuildcsproj"></a>
### ChaosCast\CakeBuild\CakeBuild.csproj

#### Project Info

- **Current Target Framework:** net8.0
- **Proposed Target Framework:** net10.0
- **SDK-style**: True
- **Project Kind:** DotNetCoreApp
- **Dependencies**: 0
- **Dependants**: 0
- **Number of Files**: 1
- **Number of Files with Incidents**: 1
- **Lines of Code**: 120
- **Estimated LOC to modify**: 0+ (at least 0.0% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["CakeBuild.csproj"]
        MAIN["<b>📦&nbsp;CakeBuild.csproj</b><br/><small>net8.0</small>"]
        click MAIN "#twitchvsintegrationprojectcakebuildcakebuildcsproj"
    end

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 158 |  |
| ***Total APIs Analyzed*** | ***158*** |  |

<a id="twitchvsintegrationprojecttwitchvsintegrationprojecttwitchvsintegrationprojectcsproj"></a>
### ChaosCast\ChaosCast\ChaosCast.csproj

#### Project Info

- **Current Target Framework:** net10.0✅
- **SDK-style**: True
- **Project Kind:** ClassLibrary
- **Dependencies**: 0
- **Dependants**: 0
- **Number of Files**: 43
- **Lines of Code**: 11656
- **Estimated LOC to modify**: 0+ (at least 0.0% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["ChaosCast.csproj"]
        MAIN["<b>📦&nbsp;ChaosCast.csproj</b><br/><small>net10.0</small>"]
        click MAIN "#twitchvsintegrationprojecttwitchvsintegrationprojecttwitchvsintegrationprojectcsproj"
    end

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 0 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 0 |  |
| ***Total APIs Analyzed*** | ***0*** |  |

