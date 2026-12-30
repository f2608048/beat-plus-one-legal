# TwoTabDJ — status, 30 December 2026

## Current delivery
The user explicitly approved one diagnostic EXE for automatic testing on their own Windows laptop after being told that CI YouTube playback is blocked. This changes the earlier requirement to deliver only after full YouTube verification: the delivered file is an explicitly labelled diagnostic prerelease, not a final verified mixer.

Release: https://github.com/f2608048/beat-plus-one-legal/releases/tag/twotab-dj-provera-0.3.1
Direct executable: https://github.com/f2608048/beat-plus-one-legal/releases/download/twotab-dj-provera-0.3.1/TwoTabDJ-Provera.exe
Version: 0.3.1
Size: 51,699,537 bytes
SHA256: b44f69869e5bafbdef0b848a107ed11c8a0a4e4adc74d733230176dcf7d35075
Built and tested source commit: 46dd73e0e52ac976f2b43d421c614a1a027c245c
The downloaded Actions binary was independently hashed and matched the released asset.

## Architecture
Standalone self-contained Windows win-x64 WinForms executable. No extension, Developer Mode, separately installed .NET runtime, or WebView2.
Uses an installed normal Chrome, falling back to Edge, with a separate persistent TwoTabDJ profile and two managed tabs, plus a small native control window.
Does not attach to the user's regular browser profile or export cookies, credentials or tokens.
Browser control uses a random loopback-only port. Sign-in mode closes the control connection, opens the same profile without debugging/control arguments, and reconnects only when the user presses “Nastavi posle prijave”.
No real Google account login has been verified on the Windows test host.

## Diagnostic behavior
Opening the EXE starts an automatic test using a non-musical spoken YouTube clip, displays progress and then a success/failure result. It tests both directions, paused cues, measured audio overlap, outgoing mute/pause and consumed-video protection.
If sign-in is required, the user can click “YouTube prijava”, sign in normally, then “Nastavi posle prijave”; testing restarts.
“Kopiraj rezultat” copies a short report only after an explicit click. No result, screenshot or browser profile is automatically uploaded. Interactive mode does not capture screenshots or page contents.
After a successful test the same program remains usable as the mixer.
The EXE is unsigned. Do not promise absence of Windows reputation warnings.

## Confirmed on the delivered executable
Windows Server 2022, Chrome 159.0.8154.59.
All 27 actual native/browser local checks passed with generated non-musical calibration noise, including three completed crossfades, exact paused cues, audio overlap, consumed-track protection, audio restoration after a full page reload, intentional manual replay, sign-in control disconnection and harmless fixture profile persistence.
The automatic-start/result UI also passed (passed=true, ui=true).
These are not physical-speaker listening results, a Windows 10 laptop test, or real Google sign-in verification.

## Still blocked in CI
The separate REAL YOUTUBE test returned FAIL: “YOUTUBE AUTHENTICATION REQUIRED: YouTube requires sign-in to confirm you are not a bot”.
Zero YouTube transitions completed in CI. The workflow as a whole is successful because the YouTube step is explicitly continue-on-error for this user-approved diagnostic delivery. Never cite the green workflow as proof of YouTube success.
No credentials, cookies, proxies or browser identity disguise were used to bypass the gate.
Do not repeat the same anonymous CI attempt as if it will resolve the account gate. The next evidence needed is the user's copied report from the diagnostic EXE.

## Evidence
Run: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52702114199
Evidence artifact: 18220049869 (retention 3 days)
Binary artifact: 18221210250 (retention 7 days)
The release asset persists independently of Actions artifact retention.

## Earlier investigation
WebView2 0.2.0 passed 18 local checks but both spoken YouTube clips hit the same gate. Microsoft documentation says Google Authentication is disabled in embedded webviews, including WebView2; that architecture was replaced.
The user's connected normal Chrome previously played the spoken clip jNQXAC9IVRw from 0:01 to 0:09, but that browser was not running the Windows mixer. This established ordinary Chrome playback only.
The current mixer uses live level dips where available, with timing fallback. It does not analyze the full song structure or perform beat matching.
The repository main branch and existing hosted sites were not changed.
