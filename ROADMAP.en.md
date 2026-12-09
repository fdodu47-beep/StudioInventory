# Roadmap – StudioInventory

As of 09.12.2026 · current version: 1.40.2 · German version: `ROADMAP.md`

Planned features, grouped by benefit. The order within each priority is a suggestion.
Completed items are ticked off and marked with the version in which they were implemented.

## Priority 1 – next

- [ ] **Phone copy via Google Drive and Android app (concept: `SYNC.md`, German)**
  The data stays local; optionally the Windows app writes a copy (without licence keys and credentials) to Google
  Drive. The Android app reads this copy; its changes come back as separate files and appear in the Windows app in the
  inbox "Wishes from the phone". Done (1.38.0): phone copy, inbox and a first Android app (offline view, new wishes).
  Next: Google Drive access directly from the app (no file picker, own Google Cloud project needed), loans, notes and
  photos with the camera, app texts in all languages.

Align the interface with the design rules in `DESIGN.md` (review of 02.12.2026):

- [ ] **Package B – wishlist and overview:** per wish only "Bought" as the main button, shop/Kleinanzeigen/offers/
  price comparison under "Research ▾", pencil instead of "Edit"; notice buttons at the top and in the overview no
  longer as main buttons.
- [ ] **Package C – reorganise settings:** groups (appearance, online services, data & backup, files);
  the jump bar exists since 1.38.1.
- [ ] **Package D – undo instead of confirmation:** reversible actions (remove image/document, unplug, take out of the
  rack, remove shop …) happen immediately, short message with "Undo".
- [ ] **Package E – type scale:** fixed sizes 12/13/14/16/20/28, nothing readable below 12 (mainly studio plan and racks).

## Priority 2 – everyday use & setup

- [ ] **Check firmware updates online**
  Query the latest firmware version from the manufacturer and compare it with the installed version or the update file in the Firmware folder.

- [ ] **Read the firmware version from the device**
  Ask connected USB MIDI devices for their firmware version via the standard request (SysEx "Identity Request") and
  enter it automatically; together with the update files this shows where an update is due.
- [ ] **Dates in the calendar**
  Export subscription renewals with notice periods, warranty ends and maintenance due as a calendar file (.ics).

## Priority 3 – overview & market

- [ ] **Value development**
  Purchase price vs. market value over time (store the history of Reverb queries), chart in the statistics.
- [ ] **Other platforms: macOS, Linux, Android, iOS and web app**
  Use the inventory on the Mac, on Linux, on phone/tablet and in the browser. This requires moving the interface
  (today WPF, Windows only) to a cross-platform technology (e.g. .NET MAUI/Avalonia or a web interface); the data
  (SQLite database and storage folders) and the language files from the internationalisation stay the same.
- [ ] **Insurance claim package**
  One click creates a ZIP file with photos, serial numbers, receipts and current values of all or selected devices for
  the insurance.
- [ ] **Songs & projects**
  Record for a song which devices, presets, patchbay setups and MIDI channels were used.

## Priority 4 – later

- [ ] **Eurorack planner** _(low priority)_
  Per case: used/free HP and power draw (+12 V / −12 V / +5 V) against the power supply capacity.
  "Does it still fit?" check for modules on the wishlist.
- [ ] **Excel/CSV import and export**
  Read in your own lists (e.g. a guitar table); column mapping in a dialog; export of the entire inventory.
- [ ] **Text PDF export** _(low priority)_
  Reports as real text PDFs instead of page images: selectable and searchable text, smaller files.
- [ ] **Change history per device**
  When price, status or firmware version changed and on which computer (pc-mucke/pc-athome).

## Further ideas

- [ ] **Software: read installed plugins:** scan VST3/CLAP folders or license managers on pc-mucke/pc-athome and suggest missing entries.
- [ ] **Software: value in the statistics:** show license value and subscription costs in the statistics and the insurance report.
- [ ] **Warranty expiry notice:** the overview shows devices whose warranty ends in the next 2–3 months.
- [ ] **Full-text search in manuals:** e.g. search "Clock Divider" or "SysEx Dump" across all manuals.
- [ ] **Power supplies:** which power supply belongs to which device (volts, amps, polarity). (Socket plan: done in 1.30.0)
- [ ] **Save setups:** save patchbay/routing states under a name and recall them.
- [ ] **QR labels:** print a sticker per device; scanning opens the data sheet.

## Done

- [x] Setup installs Localization into the program folder (user directory takes precedence) and creates demo data if no data exists yet (1.40.2)
- [x] Settings without references to old/previous folders (storage folders, WebView, PDF export); when changing the data folder, "use or overwrite existing data" (1.40.2)
- [x] Uninstalling asks whether the application data in AppData should be deleted (default: no, a second confirmation if an inventory is stored there; a data folder outside, e.g. Synology Drive, is always kept) (1.40.2)
- [x] New name StudioInventory and new brand DoeKlong with logo; settings, data folder link, credentials and backups carried over; new signing certificate, Android app with a new ID (1.40.0)
- [x] Program logo: app icon everywhere (also installer and Android app), wordmark under "About" (1.39.0), icon in the sidebar and digital signature with own certificate (1.39.1); jump links in the settings (1.38.1)
- [x] Phone copy in Google Drive (optional, per computer), wishes from the Android app in the inbox, first Android app with offline view and new wishes (1.38.0)
- [x] Design rules `DESIGN.md`; package A: pencil and bin everywhere, contrast ≥ 4.5 : 1 in all skins, consistent terms, Ctrl+N, tooltips for ⋯, title bar "Version …" (1.37.0); device details with a pencil per card, button bar "Research ▾ · Lend · Sell · More", only matching cable types offered (1.36.1)
- [x] Lent to: lend and take back with date, return-by date and return note, history per device, marking in catalog and overview; wishes from the phone via Telegram; delete wishes directly (1.36.0)
- [x] Wishlist with price alert: shop links, search in the favourite shops and Kleinanzeigen; alert below the target price, on price drops and new ads; "Offers" window, price history; WebView output folder changeable (1.35.0)
- [x] WebView: read-only phone view as a static web page in the "WebView" folder, sections and details selectable in the settings, update on exit, works offline (1.34.0)
- [x] Cable inventory: stock as quantities per type, socket per connection, comparison with the studio plan ("What do I need?"), missing cables onto the wishlist, power cable per device (1.33.0)
- [x] Windows installer (all users or only the signed-in user) with Start menu entry, desktop shortcut, update and uninstall; data per user in the AppData folder; update check at start-up with direct installation (1.32.0)
- [x] PDF / print on all overview pages: new for Eurorack, software list, sales list, files and statistics; menu item "Statistics" (1.31.0)
- [x] Connections per device (audio, MIDI, USB) wired from connection to connection, "Show in studio plan", USB hub function, new patchbay view (inputs at the top, outputs at the bottom) with connection numbers in the view and PDF; racks & power: 19" racks, power strips, rack overview (1.30.0); strips freely placeable (1.30.1)
- [x] Complete signal path through the patchbay in the device editor and in "Where is …?" (1.29.1)
- [x] Connections in the device editor: connect audio inputs/outputs, MIDI In/Out and MIDI channel to the studio plan devices (1.29.0)
- [x] Interface reworked: grouped, collapsible sidebar, global search (Ctrl+K), catalog with column sorting and multi-select, jump bar, bundled notices, short messages, display size; skins: own skins with editor, accent colour, automatic light/dark, decoration, font, high contrast, studio name/logo, PDF colours; language and help files in the Localization folder with own changes kept (1.28.0)
- [x] Data quality check (report with hiding and PDF), second backup target e.g. on an external drive, help via F1 in a separate window, cover page for the PDF manual (1.28.0)
- [x] Several installers per software with platform detection (Windows, macOS, Linux), matching installers in the reinstall checklist (1.27.0)
- [x] Built-in help (F1) and PDF manual; French and Dutch languages (1.26.0)
- [x] Own translations and new languages via the Localization folder, list of missing translations, "Reload translations" (1.25.0)
- [x] Internationalisation (i18n/l10n) using the gettext approach: one language file per language (de.txt = template), dates/numbers/prices by region (DE, UK, US), singular/plural, switching language and region without a restart, PDFs and ad texts in the selected language (1.24.0)
- [x] Files reorganised: page "Files" with documents, firmware (with update files and version detection), software & drivers (several devices per software), sounds & presets with notes; automatic conversion (1.23.0)
- [x] Shop fetch via the Edge engine when a shop blocks bots (Music Store), more shops suggested (1.22.2)
- [x] Image gallery, shops with favourites and fetch test, date picker with calendar (1.22.0)
- [x] Folder structure unified: Data (with Backups), Source (source code, updated after every build) (1.21.0)
- [x] Bilingual interface (German/English, switch in the settings) and configurable storage folders (1.20.0)
- [x] Additional storage folders Presets, Samples, Firmware and Treiber with start scan and assignment (1.19.0)
- [x] File storage: invoices, manuals and software only in the folders of the same name in the project folder (database with references), start scan with automatic assignment (1.18.0)
- [x] Software management: DAWs, plugins, libraries, editors with license, subscription notices, installation, receipts and PDF reinstall checklist (1.17.0)
- [x] Eurorack: rack in fixed rows, move modules by drag & drop, virtual rack "Not installed" (1.15.0/1.16.0)
- [x] Skins: Studio Teal, Light, Vintage Amp, Synthwave, Aluminium – switchable live (1.14.0)
- [x] Sales list: status "for sale", price suggestion from Reverb, ad text, revenue and sales history (1.13.0)
- [x] Manufacturer research: product page, manual PDFs, software/firmware downloads, YouTube videos (1.12.0; browser searches from 1.40.1)
- [x] Kleinanzeigen search (all of Germany) for wishlist and device details (1.11.0)
- [x] Assign invoices automatically: Thomann, Amazon, Gear4music; device suggestions, receipt, purchase date, warranty (1.10.0)
- [x] PDF export directly with preview instead of via the Microsoft PDF printer (1.9.0)
- [x] Online research via Reverb, ModularGrid and manufacturer pages (1.2.0; AI research via Claude API removed in 1.40.1)
- [x] Create new devices and wishes from a Thomann link (1.8.0)
- [x] Studio plan: patchbay, mixing desk, audio interface, MIDI router, MIDI channels, connection search (1.7.0)
- [x] Maintenance & care with reminders and "Maintenance due" overview (1.6.0)
- [x] Insurance list as PDF with photos, serial numbers, current values and subtotals (1.5.0)
- [x] Automatic backup on exit, restore via the settings (1.5.0)
- [x] Serial number, purchase date, dealer, warranty and receipts; "Gekauft: …" taken over from notes (1.4.0)
- [x] Synchronisation between several computers via a selectable data folder, e.g. Synology Drive (1.3.0)
