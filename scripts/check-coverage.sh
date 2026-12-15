#!/bin/bash
set -e

THRESHOLD_FILE="scripts/coverage-threshold.txt"
COVERAGE_DIR="src/Rich-RSS.Tests/coverage"
MIN_COVERAGE=$(cat "$THRESHOLD_FILE")

echo "Running tests with coverage..."
dotnet test src/Rich-RSS.Tests \
  /p:CollectCoverage=true \
  /p:CoverletOutputFormat=cobertura \
  /p:CoverletOutput=./coverage/

# Calculate Feeding namespace coverage
ACTUAL=$(python3 -c "
import xml.etree.ElementTree as ET
tree = ET.parse('$COVERAGE_DIR/coverage.cobertura.xml')
root = tree.getroot()
lt=lc=0
for cls in root.iter('class'):
    if 'Rich_RSS.Feeding' in cls.attrib['name']:
        for ln in cls.iter('line'):
            lt+=1; lc += 1 if ln.attrib['hits']!='0' else 0
print(f'{100*lc/lt:.2f}')
")

echo "Current coverage: ${ACTUAL}% (Feeding namespace)"
echo "Threshold: ${MIN_COVERAGE}%"

# Check if we meet the threshold
if (( $(echo "$ACTUAL < $MIN_COVERAGE" | bc -l) )); then
  echo "❌ Coverage below threshold!"
  exit 1
fi

# Ratchet up if we exceeded it. Floor, so the new minimum is never above
# coverage actually achieved (ceil could set a threshold we then fail).
NEW_THRESHOLD=$(python3 -c "import math; print(math.floor($ACTUAL))")
if (( $(echo "$NEW_THRESHOLD > $MIN_COVERAGE" | bc -l) )); then
  echo "$NEW_THRESHOLD" > "$THRESHOLD_FILE"
  echo "✅ Coverage improved! New threshold: ${NEW_THRESHOLD}%"
fi

exit 0
