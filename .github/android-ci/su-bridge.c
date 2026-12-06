/* Disposable hosted emulator only. Never packaged in the owner APK.
 * App clients forward stdio and commands to an adbd-started uid0 daemon, preserving
 * actual root capabilities outside Zygote's deliberately empty capability bound.
 */
#include <sys/socket.h>
#include <sys/un.h>
#include <sys/wait.h>
#include <unistd.h>
#include <signal.h>
#include <stdint.h>
#include <stddef.h>
#include <stdlib.h>
#include <stdio.h>
#include <string.h>
#include <errno.h>
#include <fcntl.h>

static struct sockaddr_un endpoint(void) {
    struct sockaddr_un address = {.sun_family = AF_UNIX};
    memcpy(address.sun_path + 1, "v2app-ci-root", 13);
    return address;
}

static int transfer(int fd, void *data, size_t length, int writing) {
    char *bytes = data;
    while (length) {
        ssize_t n = writing ? write(fd, bytes, length) : read(fd, bytes, length);
        if (n < 0 && errno == EINTR) continue;
        if (n <= 0) return -1;
        bytes += n;
        length -= n;
    }
    return 0;
}

static void serve(int client) {
    signal(SIGCHLD, SIG_DFL);
    uint32_t length;
    char control[CMSG_SPACE(3 * sizeof(int))] = {0};
    struct iovec vector = {&length, sizeof(length)};
    struct msghdr message = {.msg_iov = &vector, .msg_iovlen = 1,
        .msg_control = control, .msg_controllen = sizeof(control)};
    if (recvmsg(client, &message, MSG_WAITALL | MSG_CMSG_CLOEXEC) != (ssize_t)sizeof(length)) _exit(70);
    struct cmsghdr *header = CMSG_FIRSTHDR(&message);
    if (!header || header->cmsg_level != SOL_SOCKET || header->cmsg_type != SCM_RIGHTS ||
        header->cmsg_len != CMSG_LEN(3 * sizeof(int)) || !length || length > 65536) _exit(70);
    int descriptors[3];
    memcpy(descriptors, CMSG_DATA(header), sizeof(descriptors));
    char *command = calloc(length + 1, 1);
    if (!command || transfer(client, command, length, 0)) _exit(70);
    pid_t child = fork();
    if (child == 0) {
        for (int i = 0; i < 3; i++) if (dup2(descriptors[i], i) < 0) _exit(71);
        for (int i = 0; i < 3; i++) if (descriptors[i] > 2) close(descriptors[i]);
        close(client);
        execl("/system/bin/sh", "sh", "-c", command, (char *)0);
        _exit(71);
    }
    for (int i = 0; i < 3; i++) close(descriptors[i]);
    free(command);
    int status = 0, code = 71;
    if (child > 0) {
        pid_t waited;
        do { waited = waitpid(child, &status, 0); } while (waited < 0 && errno == EINTR);
        if (waited == child) code = WIFEXITED(status) ? WEXITSTATUS(status) : 128 + WTERMSIG(status);
    }
    transfer(client, &code, sizeof(code), 1);
    _exit(0);
}

static int daemon_main(void) {
    if (getuid() != 0 || geteuid() != 0) return 77;
    struct sockaddr_un address = endpoint();
    int listener = socket(AF_UNIX, SOCK_STREAM | SOCK_CLOEXEC, 0);
    socklen_t address_length = offsetof(struct sockaddr_un, sun_path) + 14;
    if (listener < 0 || bind(listener, (struct sockaddr *)&address, address_length) || listen(listener, 16)) {
        perror("ci root daemon bind"); return 71;
    }
    pid_t daemon = fork();
    if (daemon < 0) return 71;
    if (daemon > 0) return 0;
    setsid();
    int null_fd = open("/dev/null", O_RDWR);
    if (null_fd >= 0) { for (int i = 0; i < 3; i++) dup2(null_fd, i); if (null_fd > 2) close(null_fd); }
    signal(SIGCHLD, SIG_IGN);
    for (;;) {
        int client = accept4(listener, NULL, NULL, SOCK_CLOEXEC);
        if (client < 0) { if (errno == EINTR) continue; _exit(71); }
        struct ucred peer;
        socklen_t peer_length = sizeof(peer);
        if (getsockopt(client, SOL_SOCKET, SO_PEERCRED, &peer, &peer_length) ||
            (peer.uid != 0 && peer.uid != 2000 && (peer.uid < 10000 || peer.uid >= 20000))) {
            close(client); continue;
        }
        if (fork() == 0) { close(listener); serve(client); }
        close(client);
    }
}

int main(int argc, char **argv) {
    if (argc == 2 && !strcmp(argv[1], "--daemon")) return daemon_main();
    if (argc == 2 && !strcmp(argv[1], "--probe-app")) {
        if (setgid(10000) || setuid(10000)) return 77;
        execl("/system/xbin/su", "su", "-c",
            "test $(id -u) = 0 && test -c /dev/net/tun && iptables -t mangle -L >/dev/null && echo app-root-capabilities-ok", (char *)0);
        perror("ci app su exec"); return 71;
    }
    if (argc != 3 || strcmp(argv[1], "-c")) return 64;
    size_t size = strlen(argv[2]);
    if (!size || size > 65536) return 64;
    struct sockaddr_un address = endpoint();
    int client = socket(AF_UNIX, SOCK_STREAM | SOCK_CLOEXEC, 0);
    if (client < 0 || connect(client, (struct sockaddr *)&address,
            offsetof(struct sockaddr_un, sun_path) + 14)) { perror("ci root connect"); return 71; }
    uint32_t length = (uint32_t)size;
    int descriptors[] = {STDIN_FILENO, STDOUT_FILENO, STDERR_FILENO};
    char control[CMSG_SPACE(sizeof(descriptors))] = {0};
    struct iovec vector = {&length, sizeof(length)};
    struct msghdr message = {.msg_iov = &vector, .msg_iovlen = 1,
        .msg_control = control, .msg_controllen = sizeof(control)};
    struct cmsghdr *header = CMSG_FIRSTHDR(&message);
    header->cmsg_level = SOL_SOCKET; header->cmsg_type = SCM_RIGHTS;
    header->cmsg_len = CMSG_LEN(sizeof(descriptors));
    memcpy(CMSG_DATA(header), descriptors, sizeof(descriptors));
    if (sendmsg(client, &message, MSG_NOSIGNAL) != (ssize_t)sizeof(length) || transfer(client, argv[2], size, 1)) return 71;
    int code;
    if (transfer(client, &code, sizeof(code), 0)) return 71;
    close(client);
    return code;
}
