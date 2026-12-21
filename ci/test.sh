#!/usr/bin/env bash
# Runs the tests of an already built Release configuration and reports the results and the line
# coverage in the run summary. Nothing is uploaded and there is no coverage threshold.
# Run from the repository root after `dotnet build --configuration Release`.
set -euo pipefail

export DOTNET_CLI_UI_LANGUAGE=en
summary="${GITHUB_STEP_SUMMARY:-/dev/null}"
out=TestResults
rm -rf "$out"
mkdir -p "$out"

status=0
dotnet test Pitlane.slnx --no-build --configuration Release \
  --collect "XPlat Code Coverage" --results-directory "$out" 2>&1 | tee "$out/test.log" || status=$?

{
  echo "### Tests"
  echo '```'
  # The names of failed tests, then the totals.
  grep -E '^ +Failed |^(Passed|Failed)! ' "$out/test.log" || echo "The tests did not finish, see the log."
  echo '```'
} >>"$summary"

if [ "$status" -ne 0 ]; then
  exit "$status"
fi

dotnet tool restore
dotnet reportgenerator \
  "-reports:$out/*/coverage.cobertura.xml" \
  "-targetdir:$out/coverage" \
  "-reporttypes:MarkdownSummaryGithub;TextSummary" \
  "-classfilters:-Pitlane.Application.Persistence.Migrations.*" \
  "-title:Coverage" \
  -verbosity:Warning
sed -n '1,20p' "$out/coverage/Summary.txt"
cat "$out/coverage/SummaryGithub.md" >>"$summary"
