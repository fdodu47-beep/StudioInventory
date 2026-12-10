# Features – StudioInventory

As of 09.12.2026 · version 1.40.2 · German version: `FEATURES.md`

Native Windows app (WPF, .NET 8) for managing the home studio: devices, software, files, wiring and values.
What changed when is in `CHANGELOG.md` (German); what is planned is in `ROADMAP.en.md`.

## Inventory

| Feature | Short description |
|---|---|
| **Overview** | Start page with recently edited devices, wishlist highlights, Eurorack overview and data status. Slim notice bars for new invoices, new files, maintenance due, subscription renewals, lent devices and price alerts. |
| **Device catalog** | All devices with search, filters (category, status), sorting (also by column header), favourites; list view (default) or tiles; multi-select with bulk actions (status, category, favourite, PDF, delete); Enter/F2/Del. |
| **Device details** | Images (import, drag from the browser, Ctrl+V), formatted notes, specifications, purchase & warranty, documents, firmware with files, software & drivers, sounds & presets, links, maintenance. Every card is edited in place via its pencil; at the top only "Research ▾", lend, sell and "More" (PDF, edit everything, delete). The back link returns to the page you came from. |
| **New device from a shop** | Take over name, manufacturer, category, price, description, specifications and product photo from the product page of a registered shop (Thomann, Music Store, your own); a copied link is recognised automatically, favourite shops offer "Search at …". |
| **Shops** | Shop list in the settings (pre-filled with Thomann, Music Store, Just Music, Kirstein, Session, Musik Produktiv, Schneidersladen, Bax-Shop, Gear4music and others) with favourites and a fetch test; shops with bot protection are read via the Edge engine (WebView2); price comparison in the favourite shops from the wishlist. |
| **Image gallery** | All device images as tiles with search and filters; a click opens the device. |
| **Serial number, purchase & warranty** | Serial number, purchase date, dealer, price, warranty (can be calculated from the purchase date) and receipts per device. |
| **Wishlist** | Wanted devices with target price and dealer link; move to the inventory as bought with one click or delete directly. |
| **Wishes via Telegram** | On the go, send a shop link or device name (with target price) to your own Telegram bot; fetched at start-up and every 15 minutes, inbox "Wishes from the phone" to take over or discard; only the connected chat, key encrypted per computer. |
| **Price alert** | Checks the shop links of every wish, searches the favourite shops and reads kleinanzeigen.de (all of Germany); alert for prices below the target price, price drops and new ads; cheapest price on every wish, "Offers" window with hiding, own search term and price history; notice in the overview; check at start-up (once a day) or by button. |
| **Eurorack** | Cases at their real width (e.g. 2 × 140 HP); move modules by drag & drop – also between cases and into the virtual rack "Not installed". |
| **Studio plan** | Wiring from connection to connection: every device has its own audio inputs/outputs, MIDI Out/Thru/In and USB, created and connected in the device editor; can be shown or hidden per device (Eurorack modules hidden by default). Patchbay (points with input at the top, output at the bottom, front view in two rows), mixer, audio interface, MIDI router and USB hub with numbered connections; complete signal path (e.g. Out 1 → PX3000 point 1 → RX1202FX K1), "Where is …?", MIDI channels; everything as PDF. |
| **Racks & power** | 19" racks with rack units and power strips (position freely selectable, used units blocked); insert devices and strips into a U and plug them into sockets with a click, or assign them in the device editor; rack overview, open items and PDF. |
| **Cables** | Cable stock as quantities per type (plugs, length, quantity, colour, storage place); comparison with the studio plan via the sockets of the connections: used, free, missing; missing cables onto the wishlist with a click; cable type assignable per connection (only matching types offered); power cable per device; PDF. |
| **Lent to** | Lend with person, contact, date, return-by date and note; take back with a return note and restored status; history per device; "Lent to …" in the catalog (overdue in red), notice in the overview. |
| **Maintenance & care** | Entries such as string change, setup or cleaning with costs; reminders in months per device, general string change reminder; "Maintenance due" overview. |
| **Sales list** | Devices for sale with price suggestion (Reverb median), ad text for Kleinanzeigen, sale with revenue and date, history. |

## Software

| Feature | Short description |
|---|---|
| **Software management** | DAWs, plugins, sample libraries, editors, drivers and utilities with version, format and category, linkable to any number of devices (e.g. one driver for several devices). |
| **Licenses & subscriptions** | License management (iLok, Native Access …), account, hidden license key (show/copy), activations, transferability; subscriptions with renewal, cost per year and notice period. Notices 60 days in advance. |
| **Installation** | Installed on which computer (the current computer is marked), path, size, download page, system requirements. |
| **Installers per platform** | Any number of installers per software (e.g. Windows and macOS); platform detected from the extension (.exe/.msi, .dmg/.pkg, .deb/.AppImage) and changeable; shown as "Installer (macOS)"; the start scan attaches further installers to the same software. |
| **Reinstall checklist** | PDF per computer or for all: license managers and accounts first, then every piece of software to tick off, with the installer matching the computer (keys masked only). |

## Files & documents

| Feature | Short description |
|---|---|
| **File storage** | Invoices, manuals, software, presets, samples, firmware and drivers are stored in folders of the same name (Rechnungen, Manuals, Software, Presets, Samples, Firmware, Treiber) next to the data folder (subfolders allowed); the database only stores references. All seven folders can be changed in the settings under "Storage folders"; references to old or no longer existing locations are reset to the default at start-up. |
| **Start scan** | New files in the storage folders are detected at program start and automatically assigned to the matching device or software; unclear cases go to the dialog "Assign new files". |
| **Assign invoices** | New PDF invoices (Thomann, Amazon, Gear4music and others) are read and their items assigned to devices; receipt, purchase date, dealer, price and warranty are taken over. |
| **"Files" page** | Four searchable tabs: documents (manuals, quick start guides, receipts) · firmware · software & drivers · sounds & presets; menu with open, show in Explorer, remove; "Open folder". |
| **Firmware with files** | Update files, changelogs, instructions and update programs attached to the firmware entry; version detected from the file name, "Update available" when the file is newer than the entered version; helper files of unpacked update programs are hidden. |
| **Drivers** | Files in the Treiber folder are automatically created as software of type "driver" with version and installer and linked to the matching devices. |
| **Sounds & presets** | SysEx files, presets and sample packs per device or software, with a note (e.g. "bass for song X"); stored in Presets or Samples. |

## Research & values

| Feature | Short description |
|---|---|
| **Online research** | Images, description, used prices (Reverb), Eurorack data (ModularGrid) for free. |
| **Manufacturer research** | Ready-made browser searches for product page, manual PDFs, software/firmware downloads and YouTube videos; YouTube search can be saved as a link. |
| **Kleinanzeigen search** | Germany-wide search on kleinanzeigen.de for wishlist, device details and sales. |
| **Statistics** | Total value, estimated market value, value by category, devices by manufacturer. |
| **PDF / print** | At the top of every overview page: devices (list shown) and insurance list (with photos, current values, subtotals), wishlist, sales list (for sale and sold with revenue), Eurorack (per case with rows, HP position and usage), studio plan, racks & power, MIDI channels, software list (without license keys) and reinstall checklist, files (current tab), statistics; plus the device data sheet – with preview, save directly as PDF or print. |
| **CSV export** | Inventory as CSV for Excel. |

## Data, safety & interface

| Feature | Short description |
|---|---|
| **Installation** | Windows installer for all users or only the signed-in user (with Start menu entry, desktop shortcut, update and uninstall) or a single EXE without installation; data per user in `%APPDATA%\StudioInventory`. The setup creates the demo data if there is no data in the application folder yet. Uninstalling asks whether the application data in AppData should be deleted too (default: no, a second confirmation if an inventory is stored there); a chosen data folder outside, e.g. in Synology Drive, is always kept. |
| **Updates** | Check at start-up against the GitHub releases, notice with changes and "Install now" (silent setup or EXE replacement, restart, SHA-256 check beforehand, plus a certificate check for a signed program); digital signature with own certificate "DoeKlong"; skip, can be switched off per computer; public repository, no token needed. |
| **Android app & phone copy** | Optional per computer: a copy (without licence keys, credentials and files) as `StudioInventory-Handy.zip` in Google Drive; the Android app shows it offline and sends new wishes back via the `vom-handy` folder, which appear in "Wishes from the phone"; the main data stays local. |
| **WebView (phone view)** | Read-only web page of the inventory for the phone in the `WebView` folder of the project folder (output folder changeable) (for your own web server, e.g. Synology Web Station): search "Do I already have this?", device details, wishlist, software, cables, racks; sections and details selectable in the settings; update on exit; as an app on the home screen, usable offline via https; licence keys and credentials are never exported. |
| **Synchronisation** | Data folder freely selectable (default: `%APPDATA%\StudioInventory\Data`, e.g. also in Synology Drive); a renamed data folder is found automatically; “Move data folder” relocates the data folder and storage folders with all contents to any place; if the database is missing, the app asks instead of creating an empty inventory; if the chosen folder already contains data, the app asks "use or overwrite" (saved to Backups first); notice when the inventory is open on another computer; warning about conflict copies. |
| **Second backup target** | Additional copy per computer, e.g. on an external drive: database on exit (30 versions), images and storage folders in the background; nothing is ever deleted in the target, changed files go to `_Ersetzt`; notice after 14 days without a backup. |
| **Check data quality** | Report: devices without serial number, receipt, purchase data or image, missing files, possible duplicates; filter, "Open", hide permanently, as PDF. |
| **Automatic backup** | Backup on exit into `Data\Backups` (only after changes), number to keep adjustable, restore via the settings. |
| **Skins** | Studio Teal, Light, Vintage Amp, Synthwave, Aluminium, High contrast – switchable live, per computer; own skins as files (Skins folder) with skin editor and live preview; accent colour (skin, Windows, own); automatic light/dark like Windows or by time; decoration (knobs, tubes, grid, faders, off) and font selectable. |
| **Name and brand** | The program is called StudioInventory, the publisher is DoeKlong. App icon (sidebar, window, taskbar, installer, WebView, Android app) and the "DoeKlong" wordmark under Settings → About; source files as SVG in `Assets/Brand`. |
| **Studio & logo** | Studio name, subtitle, initials and own logo in the sidebar, the manual cover and PDF reports; PDF colours default or skin accent. |
| **Operation** | Grouped, collapsible sidebar; global search (Ctrl+K) across devices, software, files, notes and commands; short messages; display size Compact to Very large; Ctrl+N creates something new on every page; jump bars in device details and settings; Esc/Ctrl+W closes dialogs, visible keyboard focus; pencil, bin and ⋯ work the same everywhere (rules in `DESIGN.md`). |
| **Help & manual** | Menu item "Help" with table of contents and search, F1 opens the help in a separate window at the section for the current page; "Manual as PDF" creates the complete manual with cover page and table of contents in the selected language. Own help: `Localization/help-xx.md`. |
| **Language & region** | German, English, French or Dutch and the format for dates, numbers and prices (Germany, UK, USA, France, Netherlands), per computer, switchable without a restart. Interface, messages, PDF reports and ad texts are translated, with singular/plural; stored values are language-neutral. Language files: `Localization/<language>.txt` (`de.txt` = template). |
| **Own translations** | When installed with the setup, `Localization` is in the program folder; files in the `Localization` folder of the project folder take precedence. Without installation, the `Localization` folder in the project folder contains all language files (de/en/fr/nl.txt) and the help (help-xx.md) for editing; your changes are kept with new versions, new texts are added automatically; new files (e.g. `it.txt`) are new languages; missing translations in `fehlend-xx.txt`; "Reload translations" without a restart. |
| **Windows** | Dialogs automatically fit the screen height; context menus always use the normal font; date fields with a calendar in the skin colours. |
