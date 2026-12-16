# Changelog

## 1.1.1 - 2026-12-16

- The app now checks whether the cursor position was restored after a nudge and shows a status message if it was not.

## 1.1.0 - 2026-12-16

- Changed: after a nudge the app now tries to restore the previous cursor position, to avoid drift at screen edges. The result of the restore is not checked.
- Only one instance can run at a time.
- High-DPI (system DPI) support.
- New application icon.
- Renamed the app and executable to Keep Teams Active.
- Added tests for timer expiry, session lock and input failure.

## 1.0.0 - 2026-12-16

- First public release: idle-triggered mouse nudge, stop timer, tray icon, pause while the session is locked.
