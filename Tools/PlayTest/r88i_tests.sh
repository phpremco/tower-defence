#!/usr/bin/env bash
# Round 88i: the EditMode classes that read levels and maps, one after another on the STAGE's editor (run_tests takes one
# class a call). Prints a line a class and the failed tests' messages; the totals come last.
#   bash Tools/PlayTest/r88i_tests.sh [Class ...]        # without arguments: the level and map classes
set -u
cd "$(dirname "$0")/../.." || exit 1
export MSYS_NO_PATHCONV=1
grep -q '^  productName: Tower defense stage' ProjectSettings/ProjectSettings.asset || { echo "not the stage: run this from the stage copy" >&2; exit 1; }
classes=("$@")
if [ ${#classes[@]} -eq 0 ]; then
  classes=(LayoutTests LevelTests LevelDefinitionTests RoadCorridorTests WorldContentTests Continent1ContentTests CampaignTests
    LevelRosterTests DecorClearanceTests ColonyRigTests LineOfFireTests OverviewFramingTests OpeningFieldTests OpeningStagingTests
    RearNestTests PoolSpawnTests GroundEntranceRulesTests TeaserTests ExpandedBaseTests RuinGateFitTests EnvironmentArtTests
    Round60Tests Round61Tests Round63Tests Round64Tests Round65Tests Round66Tests Round83Tests Round88aTests Round88aFeelTests
    Round88bThreatTests Round88dTests Round88gTests Round88hTests Round88iTests BossFrameworkTests DroneLensTests DroneIntroTests
    ElementCoverageTests EnemyBehaviourTests StoryDataTests StoryTests WaveGrammarTests WavePreviewTests WaveStorageTests
    WaveCallTests TowerRolesTests MonocultureLedgerTests BalanceLedgerTests)
fi
passed=0; total=0
for class in "${classes[@]}"; do
  bash Tools/PlayTest/stage.sh cmd editor_status | grep -q '"playMode":"stopped"' || { echo "STAGE NOT STOPPED - abort"; exit 1; }
  result="$(bash Tools/PlayTest/stage.sh cmd run_tests --mode EditMode --filter "$class" --timeout 1500 2>&1)"
  line="$(echo "$result" | grep -o '[0-9]*/[0-9]* passed[^"]*' | head -1)"
  echo "$class: ${line:-$(echo "$result" | tail -1 | cut -c1-300)}"
  if [ -n "$line" ]; then
    p=${line%%/*}; t=${line#*/}; t=${t%% *}
    passed=$((passed + p)); total=$((total + t))
    [ "$p" = "$t" ] || echo "$result" | tail -1 | cut -c1-2500
  fi
done
echo "TOTAL: $passed/$total passed"
