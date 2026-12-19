# Beta release notes

## v0.1.0-beta.4

- Simplified and enlarged the Savage Wind-only installer interface.
- Removed SWMM+ / UKMM export controls, preferences, and export implementation from the Windows installer.
- Applied a consistent dark palette to buttons, text fields, language selectors and progress display; the activity log expands into unused screen space.
- Added a custom Breath of the Wild-inspired gold “B” application icon to the EXE and Start Menu shortcut.
- Improved Savage Wind discovery using RecompLauncher’s `library.json` (default and additional libraries, plus the installed Savage Wind path), Windows App Paths, shortcuts, standard user folders, fixed and removable-drive Recomp Library / Games / Emulation / portable roots, and Steam libraries.
- Every candidate is validated against `savagewind.exe`, `extracted/exefs/main`, `extracted/romfs/Pack/Bootup_EUen.pack`, and the matching ResourceSizeTable file before it is offered.
- Existing install, backup, restore, language and updater behavior is retained.

**Validation note:** The code and package are statically reviewed here. The Publisher run on Windows performs the actual EXE build; real-machine finder and DPI testing must then be confirmed on the user's computer.
