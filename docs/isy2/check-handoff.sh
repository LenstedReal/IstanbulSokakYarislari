#!/usr/bin/env bash
set -euo pipefail
for c in UNITY_ANDROID UNITY_IOS UNITY_EDITOR%3BUNITY_ANDROID UNITY_ANDROID%3BDEVELOPMENT_BUILD RELEASE_NONE;do dotnet build ci/IsyCheck.csproj -p:NuGetAudit=false -p:DefineConstants=$c; done
python3 validate_isy.py
python3 scripts/alaz_test.py
for t in DragChecks FrameChecks;do dotnet run --project ci/$t/$t.csproj -p:NuGetAudit=false;done
