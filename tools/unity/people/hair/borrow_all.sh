# borrow_all.sh <list>: every line of a list, four at a time
cd ${SF_SCRATCH:?}/pf/bw; one(){ read -r n i d o <<<"$1"; R=; case $i in own_W*|own_F*) R=--rings-off;; esac; NAME=$n RINGS=$R bash borrow.sh $i $d $o | grep -iE "error|cannot|no such"; }; export -f one; tr '\n' '\0' < $1 | xargs -0 -P4 -I{} bash -c 'one "$1"' _ {}
