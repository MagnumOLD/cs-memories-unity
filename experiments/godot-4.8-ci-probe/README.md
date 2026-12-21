# Godot 4.8 CI probe

Disposable technical test only. This folder is isolated from the production Unity project.

The GitHub Actions workflow validates headless editor import, runs a headless scene smoke test, exports a Windows x86_64 executable, verifies it is a PE32+ binary, and uploads the executable as an artifact. It performs two independent export runs.
