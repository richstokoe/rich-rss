#!/bin/bash
# Housekeeping: Retain only the last 30 test result files.
# Usage: ./cleanup-reports.sh [test-results-dir]

TEST_DIR="${1:-./TestResults}"

if [ ! -d "$TEST_DIR" ]; then
    echo "Directory $TEST_DIR does not exist."
    exit 0
fi

# Count existing HTML files
FILE_COUNT=$(find "$TEST_DIR" -maxdepth 1 -name "*.html" | wc -l)

if [ "$FILE_COUNT" -le 30 ]; then
    echo "Only $FILE_COUNT report(s) found. No cleanup needed."
    exit 0
fi

# Keep the 30 most recent, delete the rest
find "$TEST_DIR" -maxdepth 1 -name "*.html" -printf '%T@ %p\n' | sort -rn | tail -n +31 | cut -d' ' -f2- | xargs rm -f

NEW_COUNT=$(find "$TEST_DIR" -maxdepth 1 -name "*.html" | wc -l)
echo "Cleaned up $((FILE_COUNT - NEW_COUNT)) old reports. Retaining last $NEW_COUNT."