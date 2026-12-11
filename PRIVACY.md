# Privacy policy

The launcher has no analytics or telemetry SDK, no advertising, and does not ask for game or administrator credentials.

On opening, it checks signed launcher-update metadata over HTTPS from runownia.master-homelab.pl and downloads a newer launcher EXE if available. It also resolves that domain and attempts a TCP connection to port 44405 to check login-server availability. On game update/repair it requests release metadata, signatures, file indexes and client archives or individual changed files over HTTPS from the same domain. The server and network services necessarily receive the connecting IP address and ordinary request information; update requests currently identify themselves as RunowniaLauncher/1.0. These operations are part of the launcher, not a promise that the separate game client makes no other connections.

Buttons for news, registration and contact open the default browser on that domain. Those pages and the downloaded game are separate applications with their own behavior.

Config.ini, cached downloads, installation pointers and client releases remain in the local launcher folder. Config.ini may contain a saved game username. The launcher copies that file locally during updates and does not upload it.

“Graj bez sprawdzania” skips game-update requests, but startup launcher-update and status requests have already occurred. To avoid startup network checks, do not open the launcher. Uninstall by following README.md. Questions: https://runownia.master-homelab.pl/contact
