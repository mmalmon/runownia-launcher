# Privacy policy

The launcher has no analytics or telemetry SDK, no advertising, and does not ask for game or administrator credentials.

On opening, it resolves runownia.master-homelab.pl and attempts a TCP connection to port 44405 to check login-server availability. On update/repair it requests release metadata, signatures and client archives over HTTPS from the same domain. The server and network services necessarily receive the connecting IP address and ordinary request information; the launcher identifies itself as RunowniaLauncher/1.0 for update requests. These operations are part of the launcher, not a promise that the separate game client makes no other connections.

Buttons for news, registration and contact open the default browser on that domain. Those pages and the downloaded game are separate applications with their own behavior.

Config.ini, cached downloads, installation pointers and client releases remain in the local launcher folder. Config.ini may contain a saved game username. The launcher copies that file locally during updates and does not upload it.

To avoid the startup availability check, do not open the launcher. “Graj bez sprawdzania” avoids update requests but the startup status check has already occurred. Uninstall by following README.md. Questions: https://runownia.master-homelab.pl/contact
