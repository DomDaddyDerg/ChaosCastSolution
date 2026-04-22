# 01-upgrade-cakebuild: Upgrade CakeBuild project to net10.0

CakeBuild currently targets net8.0 and must be updated to net10.0. This involves updating the TargetFramework in the project file and bumping any NuGet packages that have a recommended upgrade for net10.0 (NuGet.0002). The main project (TwitchVsIntegrationProject) is already on net10.0 and requires no TFM change, but should be checked for any package updates.

After updating both project files and packages, restore dependencies and build the full solution to confirm zero errors.

**Done when**: Both projects target net10.0, all recommended NuGet packages are updated, and the solution builds with 0 errors.
