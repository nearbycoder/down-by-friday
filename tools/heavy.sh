#!/usr/bin/perl
# At most N heavy jobs of this game at once on a shared machine (default 2, next to the one main editor, which has a pool of its own), at niceness 10 in all (NICE=0: the one main editor):  tools/heavy.sh <command...>     SLOTS=2  POOL=heavy
# The place belongs to this process alone, so helpers a build leaves running do not keep it. Nested calls run straight away.
use Fcntl ":flock"; my $n = $ENV{SLOTS} || 2; my $p = $ENV{POOL} || "heavy"; my $d = "$ENV{HOME}/idle8/locks/down-by-friday"; my $f;
if ($ENV{DBF_HEAVY}) { exec(@ARGV) or die "cannot run @ARGV\n"; }
system("mkdir", "-p", $d);
W: while (1) { for my $i (1..$n) { open($f, ">>", "$d/$p.$i") or die; last W if flock($f, LOCK_EX | LOCK_NB); close $f; } select(undef, undef, undef, 0.4); }
$ENV{DBF_HEAVY} = 1; my $k = fork(); if (!$k) { close $f; my $more = (defined $ENV{NICE} ? $ENV{NICE} : 10) - getpriority(0, 0); exec("/usr/bin/nice", "-n", $more > 0 ? $more : 0, @ARGV) or die "cannot run @ARGV\n"; }
for my $s (qw(INT TERM HUP)) { $SIG{$s} = sub { kill $s, $k }; } 1 while waitpid($k, 0) < 0 && $!{EINTR}; exit($? & 127 ? 128 + ($? & 127) : $? >> 8);
