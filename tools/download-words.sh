#!/bin/bash
set -e

if [ -t 1 ]; then
    ANSI_RESET="$(tput sgr0)"
    ANSI_CYAN="`[ $(tput colors) -ge 16 ] && tput setaf 14 || tput setaf 6 bold`"
fi
trap "echo -n \"$ANSI_RESET\"" EXIT
trap "exit 113" HUP INT QUIT PIPE TERM

TEMP_DIR="`mktemp -d /tmp/$(basename $0).XXXXXX`"
trap "echo -n \"$ANSI_RESET\" ; rm -rf \"$TEMP_DIR\"" EXIT SIGHUP SIGINT SIGQUIT SIGPIPE SIGTERM


pushd $TEMP_DIR >/dev/null


# Banned Word List

echo "${ANSI_CYAN}Banned Word List${ANSI_RESET}"
wget -qO- http://www.bannedwordlist.com/lists/swearWords.txt | tr -d ' ' | tr -d "\r" | tr '[:upper:]' '[:lower:]' | sort | uniq > Bad.txt
echo "Using $( cat Bad.txt | wc -l ) words"


# WordNet

echo "${ANSI_CYAN}WordNet${ANSI_RESET}"
wget -qO- https://wordnetcode.princeton.edu/3.0/WordNet-3.0.tar.gz | tar -xzv >/dev/null
egrep -v "^  " WordNet-3.0/dict/data.* | cut -d' ' -f5 | egrep "^[a-z]{4,6}$" | grep -v '\(.\)\1' | egrep -v "[^aeiou][^aeiou][^aeiouy]" | sort | uniq > English.tmp
comm -23 English.tmp Bad.txt > English.txt
rm English.tmp
echo "Using $( cat English.txt | wc -l ) words"


# Popular Baby Names

echo "${ANSI_CYAN}Popular Baby Names${ANSI_RESET}"
wget -q https://www.ssa.gov/OACT/babynames/names.zip -O names.zip
unzip -o names.zip -d names/ >/dev/null
awk 'BEGIN {FS=","} {if ($3>113) print tolower($1)}' names/yob20*.txt | egrep "^[a-z]{4,6}$" | egrep -v "[^aeiou][^aeiou]" | egrep -v "[aeiou][aeiou]" | sort | uniq > Names.tmp
comm -23 Names.tmp Bad.txt > Names.txt
rm Names.tmp
echo "Using $( cat Names.txt | wc -l ) words"


# King James Bible

echo "${ANSI_CYAN}King James Bible${ANSI_RESET}"
wget -qO- https://www.gutenberg.org/ebooks/30.txt.utf-8 | tr '[:blank:]' '\n' | egrep "^[a-z]{4,6}$" | grep -v '\(.\)\1' | egrep -v "[^aeiou][^aeiou][^aeiouy]" | egrep -v "bd|bh|cq|hk|hn|kh|rd|est|eth|tch" | sort | uniq -c | sort -nrk1 | awk '{if ($1>3) print $2}' | sort > Bible.tmp
comm -23 Bible.tmp Bad.txt > Bible.txt
rm Bible.tmp
echo "Using $( cat Bible.txt | wc -l ) words"


# William Shakespeare

echo "${ANSI_CYAN}William Shakespeare${ANSI_RESET}"
wget -qO- https://www.gutenberg.org/ebooks/100.txt.utf-8 | tr '[:blank:]' '\n' | egrep "^[a-z]{4,6}$" | grep -v '\(.\)\1' | egrep -v "[^aeiou][^aeiou][^aeiouy]" | egrep -v "bd|bh|cq|hk|hn|kh|rd|est|eth|tch" | sort | uniq -c | sort -nrk1 | awk '{if ($1>3) print $2}' | sort > WilliamShakespeare.tmp
comm -23 WilliamShakespeare.tmp Bad.txt > WilliamShakespeare.txt
rm WilliamShakespeare.tmp
echo "Using $( cat WilliamShakespeare.txt | wc -l ) words"


# Jane Austen

echo "${ANSI_CYAN}Jane Austen${ANSI_RESET}"
wget -qO- https://www.gutenberg.org/ebooks/31100.txt.utf-8 | tr '[:blank:]' '\n' | egrep "^[a-z]{4,6}$" | grep -v '\(.\)\1' | egrep -v "[^aeiou][^aeiou][^aeiouy]" | egrep -v "bd|bh|cq|hk|hn|kh|rd|est|eth|tch" | sort | uniq -c | sort -nrk1 | awk '{if ($1>2) print $2}' | sort > JaneAusten.tmp
comm -23 JaneAusten.tmp Bad.txt > JaneAusten.txt
rm JaneAusten.tmp
echo "Using $( cat JaneAusten.txt | wc -l ) words"



# Done

popd >/dev/null

cp $TEMP_DIR/English.txt            src/Bimil.Core/Assets/English.txt
cp $TEMP_DIR/Names.txt              src/Bimil.Core/Assets/Names.txt
cp $TEMP_DIR/Bible.txt              src/Bimil.Core/Assets/Bible.txt
cp $TEMP_DIR/WilliamShakespeare.txt src/Bimil.Core/Assets/WilliamShakespeare.txt
cp $TEMP_DIR/JaneAusten.txt         src/Bimil.Core/Assets/JaneAusten.txt
