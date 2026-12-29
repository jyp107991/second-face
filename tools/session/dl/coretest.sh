#!/bin/bash
# coretest.sh <run> : failed tests of a Core run
S=/tmp/claude-0/s/249632833858/scratchpad
J=$(gh api repos/jyp107991/second-face/actions/runs/$1/jobs --jq '.jobs[0].id'); gh api repos/jyp107991/second-face/actions/jobs/$J/logs 2>/dev/null | grep -vi "password\|email" > $S/look/core_$1_SECRET.log
grep "  Failed \|error CS\|Passed!\|Failed!" $S/look/core_$1_SECRET.log | cut -c30-230
