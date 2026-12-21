#!/usr/bin/env bash
# Fails when any NuGet package, direct or transitive, has a known vulnerability.
# Run from the repository root after `dotnet restore`.
#
# The build only warns about these (see Directory.Build.props). `dotnet list package` exits 0
# whether or not it finds anything, so the result has to be read from its output.
set -euo pipefail

export DOTNET_CLI_UI_LANGUAGE=en

report=$(dotnet list Pitlane.slnx package --vulnerable --include-transitive)
echo "$report"

if grep -q 'has the following vulnerable packages' <<<"$report"; then
  {
    echo "### ❌ Vulnerable NuGet packages"
    echo '```'
    echo "$report"
    echo '```'
  } >>"${GITHUB_STEP_SUMMARY:-/dev/null}"
  echo "::error::vulnerable NuGet packages found, see the table above"
  exit 1
fi

echo "### ✅ No vulnerable NuGet packages" >>"${GITHUB_STEP_SUMMARY:-/dev/null}"
