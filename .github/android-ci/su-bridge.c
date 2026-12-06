/* Hosted disposable emulator only. Never packaged in the owner APK. */
#include <unistd.h>
#include <stdio.h>
#include <string.h>
int main(int argc, char **argv) {
    if (argc != 3 || strcmp(argv[1], "-c")) return 64;
    if (setgid(0) || setuid(0) || geteuid() != 0) { perror("ci su uid"); return 77; }
    execl("/system/bin/sh", "sh", "-c", argv[2], (char *)0);
    perror("ci su exec"); return 71;
}
